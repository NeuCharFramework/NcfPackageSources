new Vue({
    el: '.senmapic-manual',
    data() {
        return {
            running: false,
            controlBusy: false,
            activeRunId: null,
            chartReady: false,
            hasRun: false,
            runStatus: '',
            items: [],
            elapsedMilliseconds: 0,
            savedTaskId: null,
            savedHtmlDirectory: null,
            form: {
                name: '',
                startUrl: '',
                maxThread: 2,
                maxBuildMinutes: 5,
                maxDeep: 2,
                maxPageCount: 20,
                saveTask: false,
                saveHtml: false
            }
        }
    },
    computed: {
        successCount() {
            return this.items.filter(item => this.isSuccess(item.statusCode)).length
        },
        failedCount() {
            return this.items.length - this.successCount
        },
        averageResponseMilliseconds() {
            if (!this.items.length) return 0
            return Math.round(this.items.reduce((total, item) => total + item.responseTimeMilliseconds, 0) / this.items.length)
        },
        totalBytes() {
            return this.items.reduce((total, item) => total + item.sizeBytes, 0)
        },
        chartItems() {
            return this.items
                .slice()
                .sort((left, right) => right.responseTimeMilliseconds - left.responseTimeMilliseconds)
                .slice(0, 20)
        },
        maxChartResponseTime() {
            return Math.max(1, ...this.chartItems.map(item => item.responseTimeMilliseconds))
        },
        summaryCards() {
            return [
                { label: this.translate('SenMapic.Manual.TotalPages'), value: this.items.length },
                { label: this.translate('SenMapic.Manual.SuccessPages'), value: this.successCount },
                { label: this.translate('SenMapic.Manual.FailedPages'), value: this.failedCount },
                { label: this.translate('SenMapic.Manual.AverageResponse'), value: this.formatMilliseconds(this.averageResponseMilliseconds) },
                { label: this.translate('SenMapic.Manual.TotalSize'), value: this.formatBytes(this.totalBytes) },
                { label: this.translate('SenMapic.Manual.Elapsed'), value: this.formatMilliseconds(this.elapsedMilliseconds) }
            ]
        },
        saveTaskText() {
            return this.translate('SenMapic.Manual.SavedTask')
        },
        saveHtmlText() {
            return this.translate('SenMapic.Manual.SavedHtmlFiles')
        },
        runStatusText() {
            const statusKeys = {
                Completed: 'SenMapic.Manual.StatusCompleted',
                Failed: 'SenMapic.Manual.StatusFailed',
                Paused: 'SenMapic.Manual.StatusPaused',
                Stopping: 'SenMapic.Manual.StatusStopping',
                Stopped: 'SenMapic.Manual.StatusStopped'
            }
            const key = statusKeys[this.runStatus] || 'SenMapic.Manual.StatusRunning'
            return this.translate(key)
        },
        isPaused() {
            return this.runStatus === 'Paused'
        },
        isStopping() {
            return this.runStatus === 'Stopping'
        }
    },
    methods: {
        translate(key) {
            const translations = window.senMapicManualTranslations || {}
            return translations[key] || ncfT(key)
        },
        isSuccess(statusCode) {
            return statusCode >= 200 && statusCode < 400
        },
        formatMilliseconds(value) {
            return `${Number(value || 0).toLocaleString()} ms`
        },
        formatBytes(value) {
            const bytes = Number(value || 0)
            if (bytes < 1024) return `${bytes.toLocaleString()} B`
            if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
            return `${(bytes / (1024 * 1024)).toFixed(2)} MB`
        },
        barWidth(responseTime) {
            return this.chartReady
                ? `${Math.max(1, responseTime / this.maxChartResponseTime * 100)}%`
                : '0%'
        },
        applyProgress(progress) {
            this.hasRun = true
            this.runStatus = progress.status || this.runStatus
            this.items = progress.items || []
            this.elapsedMilliseconds = progress.elapsedMilliseconds || 0
            this.savedTaskId = progress.taskId
            this.savedHtmlDirectory = progress.savedHtmlDirectory
            this.activeRunId = progress.runId || this.activeRunId
            if (progress.status === 'Completed' || progress.status === 'Stopped') {
                const target = progress.taskId
                    ? `--taskId=${progress.taskId}`
                    : `--runId=${progress.runId}`
                window.NCF_ADMIN_FOOTER_AI_INITIAL_MESSAGE =
                    `/analyze-senmapic ${target} Analyze the crawled site's main topics, key pages, repeated patterns, and notable findings; cite source URLs.`
                if (window.NCF_ADMIN_FOOTER_INITIAL_STATE) {
                    window.NCF_ADMIN_FOOTER_INITIAL_STATE.footerAiInitialMessage =
                        window.NCF_ADMIN_FOOTER_AI_INITIAL_MESSAGE
                }
            }
            this.chartReady = false
            if (this.items.length) {
                this.$nextTick(() => {
                    window.setTimeout(() => { this.chartReady = true }, 50)
                })
            }
        },
        async controlCrawl(action) {
            if (!this.activeRunId || this.controlBusy) return
            if (action === 'stop') {
                try {
                    await this.$confirm(
                        this.translate('SenMapic.Task.ConfirmStop'),
                        ncfT('Common.Prompt'),
                        { type: 'warning' }
                    )
                } catch (reason) {
                    if (reason !== 'cancel' && reason !== 'close') {
                        this.$message.error(String(reason))
                    }
                    return
                }
            }

            this.controlBusy = true
            try {
                await service.post('/Admin/SenMapic/Index?handler=Control', { runId: this.activeRunId, action })
                if (action === 'stop') this.runStatus = 'Stopping'
                this.$message.success(this.translate('SenMapic.Task.ControlSent'))
            } catch (error) {
                this.$message.error(error.response?.data?.message || this.translate('SenMapic.Manual.Failed'))
            } finally {
                this.controlBusy = false
            }
        },
        async runCrawl() {
            if (this.running) return
            if (!this.form.startUrl) {
                this.$message.warning(this.translate('SenMapic.Manual.InvalidUrl'))
                return
            }
            if (this.form.saveTask && !this.form.name.trim()) {
                this.$message.warning(this.translate('SenMapic.Validation.EnterTaskName'))
                return
            }

            this.running = true
            this.chartReady = false
            this.hasRun = false
            this.runStatus = 'Running'
            this.activeRunId = null
            this.items = []
            this.savedTaskId = null
            this.savedHtmlDirectory = null
            this.elapsedMilliseconds = 0
            const runId = window.crypto?.randomUUID
                ? window.crypto.randomUUID()
                : 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, character => {
                    const random = Math.random() * 16 | 0
                    return (character === 'x' ? random : (random & 0x3 | 0x8)).toString(16)
                })
            this.hasRun = true
            this.activeRunId = runId
            let requestFinished = false
            let requestError = null
            const crawlRequest = service.post('/Admin/SenMapic/Index?handler=Crawl', { ...this.form, runId })
                .then(response => response)
                .catch(error => {
                    requestError = error
                    return null
                })
                .finally(() => { requestFinished = true })
            try {
                while (!requestFinished) {
                    await new Promise(resolve => window.setTimeout(resolve, 1500))
                    if (requestFinished) break
                    try {
                        const progress = await service.get(`/Admin/SenMapic/Index?handler=Progress&runId=${encodeURIComponent(runId)}`)
                        this.applyProgress(progress.data)
                        if (progress.data.status === 'Failed') break
                    } catch (pollError) {
                        if (pollError.response?.status !== 404) {
                            console.warn('Unable to refresh SenMapic crawl progress.', pollError)
                        }
                    }
                }
                const response = await crawlRequest
                if (requestError) throw requestError
                this.applyProgress(response.data)
                this.$message.success(this.runStatus === 'Stopped'
                    ? this.translate('SenMapic.Manual.Stopped')
                    : this.translate('SenMapic.Manual.Completed'))
            } catch (error) {
                const responseData = error.response?.data
                if (responseData?.status) this.runStatus = responseData.status
                if (responseData?.items) this.items = responseData.items
                const message = responseData?.message
                    || responseData?.errorMessage
                    || `${this.translate('SenMapic.Manual.Failed')}${error.response?.status ? ` (HTTP ${error.response.status})` : ''}`
                this.$message.error(message)
            } finally {
                this.running = false
            }
        }
    }
})
