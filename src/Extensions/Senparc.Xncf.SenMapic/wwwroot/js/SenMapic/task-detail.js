new Vue({
    el: '.admin-site',
    data() {
        return {
            task: {},
            controlBusy: false,
            liveIsPaused: false,
            liveIsStopping: false,
            stats: {
                totalUrls: 0,
                successUrls: 0,
                failedUrls: 0
            },
            async controlTask(action) {
                if (this.controlBusy) return;
                if (action === 'stop') {
                    try {
                        await this.$confirm(
                            this.translate('SenMapic.Task.ConfirmStop'),
                            ncfT('Common.Prompt'),
                            { type: 'warning' }
                        );
                    } catch (reason) {
                        if (reason !== 'cancel' && reason !== 'close') this.$message.error(String(reason));
                        return;
                    }
                }

                this.controlBusy = true;
                try {
                    const id = this.getTaskId();
                    await service.post(`/Admin/SenMapic/Task/Detail?handler=Control&id=${id}&action=${encodeURIComponent(action)}`, {});
                    if (action === 'pause') this.liveIsPaused = true;
                    if (action === 'resume') this.liveIsPaused = false;
                    if (action === 'stop') this.liveIsStopping = true;
                    this.$message.success(this.translate('SenMapic.Task.ControlSent'));
                    await this.pollProgress();
                } catch (error) {
                    this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.LoadTaskFailed'));
                } finally {
                    this.controlBusy = false;
                }
            },
            domains: [],
            activeTab: '',
            urlList: [],
            liveItems: [],
            liveElapsedMilliseconds: 0,
            progressPollTimer: null,
            loading: false,
            currentPage: 1,
            pageSize: 10,
            total: 0
        }
    },
    mounted() {
        const id = this.getTaskId();
        this.loadTask(id).then(task => {
            if (task && Number(task.status) === 1) this.pollProgress();
        });
        this.loadStats(id);
    },
    beforeDestroy() {
        if (this.progressPollTimer) window.clearTimeout(this.progressPollTimer);
    },
    computed: {
        liveSuccessCount() {
            return this.liveItems.filter(item => this.isSuccess(item.statusCode)).length;
        },
        liveFailedCount() {
            return this.liveItems.length - this.liveSuccessCount;
        },
        liveAverageResponseMilliseconds() {
            if (!this.liveItems.length) return 0;
            return Math.round(this.liveItems.reduce((sum, item) => sum + item.responseTimeMilliseconds, 0) / this.liveItems.length);
        },
        liveTotalBytes() {
            return this.liveItems.reduce((sum, item) => sum + item.sizeBytes, 0);
        },
        liveChartItems() {
            return this.liveItems
                .slice()
                .sort((left, right) => right.responseTimeMilliseconds - left.responseTimeMilliseconds)
                .slice(0, 20);
        },
        liveMaxResponseTime() {
            return Math.max(1, ...this.liveChartItems.map(item => item.responseTimeMilliseconds));
        },
        liveSummaryCards() {
            return [
                { label: this.translate('SenMapic.Manual.TotalPages'), value: this.liveItems.length },
                { label: this.translate('SenMapic.Manual.SuccessPages'), value: this.liveSuccessCount },
                { label: this.translate('SenMapic.Manual.FailedPages'), value: this.liveFailedCount },
                { label: this.translate('SenMapic.Manual.AverageResponse'), value: this.formatMilliseconds(this.liveAverageResponseMilliseconds) },
                { label: this.translate('SenMapic.Manual.TotalSize'), value: this.formatBytes(this.liveTotalBytes) },
                { label: this.translate('SenMapic.Manual.Elapsed'), value: this.formatMilliseconds(this.liveElapsedMilliseconds) }
            ];
        },
        liveStatusText() {
            if (this.liveIsStopping) return this.translate('SenMapic.Manual.StatusStopping');
            if (this.liveIsPaused) return this.translate('SenMapic.Manual.StatusPaused');
            return this.translate('SenMapic.Manual.StatusRunning');
        }
    },
    methods: {
        getTaskId() {
            const params = new URLSearchParams(window.location.search);
            return params.get('id');
        },
        async loadTask(id) {
            try {
                const res = await service.get(`/Admin/SenMapic/Task/Detail?handler=Task&id=${id}`);
                this.task = res.data.data;
                return this.task;
            } catch (error) {
                this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.LoadTaskFailed'));
                return null;
            }
        },
        async pollProgress() {
            try {
                const id = this.getTaskId();
                const res = await service.get(`/Admin/SenMapic/Task/Detail?handler=Progress&id=${id}`);
                const data = res.data.data;
                if (data.progress) {
                    this.liveItems = data.progress.items || [];
                    this.liveElapsedMilliseconds = data.progress.elapsedMilliseconds || 0;
                    this.liveIsPaused = Boolean(data.progress.isPaused);
                    this.liveIsStopping = Boolean(data.progress.isStopping);
                } else {
                    this.liveIsPaused = false;
                    this.liveIsStopping = false;
                }
                this.task = {
                    ...data.task,
                    crawledPages: data.progress ? this.liveItems.length : data.task.crawledPages
                };

                if (Number(this.task.status) === 1) {
                    this.progressPollTimer = window.setTimeout(() => this.pollProgress(), 1500);
                    return;
                }

                this.liveItems = [];
                this.progressPollTimer = null;
                await Promise.all([this.loadTask(id), this.loadStats(id)]);
            } catch (error) {
                console.warn('Unable to refresh SenMapic task progress.', error);
                this.progressPollTimer = window.setTimeout(() => this.pollProgress(), 3000);
            }
        },
        translate(key) {
            const translations = window.senMapicManualTranslations || {};
            return translations[key] || ncfT(key);
        },
        isSuccess(statusCode) {
            return statusCode >= 200 && statusCode < 400;
        },
        formatMilliseconds(value) {
            return `${Number(value || 0).toLocaleString()} ms`;
        },
        formatBytes(value) {
            const bytes = Number(value || 0);
            if (bytes < 1024) return `${bytes.toLocaleString()} B`;
            if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
            return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
        },
        liveBarWidth(responseTime) {
            return `${Math.max(1, responseTime / this.liveMaxResponseTime * 100)}%`;
        },
        async loadStats(id) {
            try {
                const res = await service.get(`/Admin/SenMapic/Task/Detail?handler=Stats&id=${id}`);
                this.stats = res.data.data;
                this.domains = res.data.data.domains;
                if (this.domains.length > 0) {
                    this.activeTab = this.domains[0];
                    this.loadUrlList();
                }
            } catch (error) {
                this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.LoadTaskFailed'));
            }
        },
        async loadUrlList() {
            this.loading = true;
            try {
                const id = this.getTaskId();
                const res = await service.get(`/Admin/SenMapic/Task/Detail?handler=UrlList&id=${id}&domain=${this.activeTab}&page=${this.currentPage}&pageSize=${this.pageSize}`);
                this.urlList = res.data.data.items;
                this.total = res.data.data.total;
            } catch (error) {
                this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.LoadTaskFailed'));
            } finally {
                this.loading = false;
            }
        },
        handleTabClick() {
            this.currentPage = 1;
            this.loadUrlList();
        },
        handleSizeChange(val) {
            this.pageSize = val;
            this.loadUrlList();
        },
        handleCurrentChange(val) {
            this.currentPage = val;
            this.loadUrlList();
        },
        getStatusType(status) {
            const map = {
                '-1': 'danger',
                '0': 'info',
                '1': 'warning',
                '2': 'success',
                '3': 'info'
            };
            return map[status] || 'info';
        },
        getStatusText(status) {
            const map = {
                '-1': ncfT('SenMapic.Status.Error'),
                '0': ncfT('SenMapic.Status.Waiting'),
                '1': ncfT('SenMapic.Status.Running'),
                '2': ncfT('SenMapic.Status.Completed'),
                '3': ncfT('SenMapic.Status.Stopped')
            };
            const localizedStatuses = window.senMapicTaskStatusLabels || {};
            return localizedStatuses[String(status)] || map[String(status)] || ncfT('SenMapic.Status.Unknown');
        },
        formatDateTime(value) {
            if (!value) return '-';
            const date = new Date(value);
            return Number.isNaN(date.getTime()) ? value : date.toLocaleString();
        },
        getHttpStatusType(code) {
            if (code >= 200 && code < 300) return 'success';
            if (code >= 300 && code < 400) return 'warning';
            if (code >= 400) return 'danger';
            return 'info';
        }
    }
});
