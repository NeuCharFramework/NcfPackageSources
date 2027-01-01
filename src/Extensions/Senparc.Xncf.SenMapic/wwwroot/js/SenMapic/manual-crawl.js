new Vue({
    el: '.senmapic-manual',
    data() {
        return {
            running: false,
            chartReady: false,
            hasRun: false,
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
                { label: ncfT('SenMapic.Manual.TotalPages'), value: this.items.length },
                { label: ncfT('SenMapic.Manual.SuccessPages'), value: this.successCount },
                { label: ncfT('SenMapic.Manual.FailedPages'), value: this.failedCount },
                { label: ncfT('SenMapic.Manual.AverageResponse'), value: this.formatMilliseconds(this.averageResponseMilliseconds) },
                { label: ncfT('SenMapic.Manual.TotalSize'), value: this.formatBytes(this.totalBytes) },
                { label: ncfT('SenMapic.Manual.Elapsed'), value: this.formatMilliseconds(this.elapsedMilliseconds) }
            ]
        },
        saveTaskText() {
            return ncfT('SenMapic.Manual.SavedTask')
        },
        saveHtmlText() {
            return ncfT('SenMapic.Manual.SavedHtmlFiles')
        }
    },
    methods: {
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
        async runCrawl() {
            if (this.running) return
            if (!this.form.startUrl) {
                this.$message.warning(ncfT('SenMapic.Manual.InvalidUrl'))
                return
            }
            if (this.form.saveTask && !this.form.name.trim()) {
                this.$message.warning(ncfT('SenMapic.Validation.EnterTaskName'))
                return
            }

            this.running = true
            this.chartReady = false
            this.hasRun = false
            this.items = []
            this.savedTaskId = null
            this.savedHtmlDirectory = null
            try {
                const response = await service.post('/Admin/SenMapic/Index?handler=Crawl', this.form)
                this.hasRun = true
                this.items = response.data.items || []
                this.elapsedMilliseconds = response.data.elapsedMilliseconds || 0
                this.savedTaskId = response.data.taskId
                this.savedHtmlDirectory = response.data.savedHtmlDirectory
                if (this.items.length) {
                    this.$nextTick(() => {
                        window.setTimeout(() => { this.chartReady = true }, 50)
                    })
                }
                this.$message.success(ncfT('SenMapic.Manual.Completed'))
            } catch (error) {
                const responseData = error.response?.data
                const message = responseData?.message
                    || responseData?.errorMessage
                    || `${ncfT('SenMapic.Manual.Failed')}${error.response?.status ? ` (HTTP ${error.response.status})` : ''}`
                this.$message.error(message)
            } finally {
                this.running = false
            }
        }
    }
})
