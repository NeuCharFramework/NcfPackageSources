new Vue({
    el: '.admin-site',
    data() {
        return {
            task: {},
            stats: {
                totalUrls: 0,
                successUrls: 0,
                failedUrls: 0
            },
            domains: [],
            activeTab: '',
            urlList: [],
            loading: false,
            currentPage: 1,
            pageSize: 10,
            total: 0
        }
    },
    mounted() {
        const id = this.getTaskId();
        this.loadTask(id);
        this.loadStats(id);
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
            } catch (error) {
                this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.LoadTaskFailed'));
            }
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
                '2': 'success'
            };
            return map[status] || 'info';
        },
        getStatusText(status) {
            const map = {
                '-1': ncfT('SenMapic.Status.Error'),
                '0': ncfT('SenMapic.Status.Waiting'),
                '1': ncfT('SenMapic.Status.Running'),
                '2': ncfT('SenMapic.Status.Completed')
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
