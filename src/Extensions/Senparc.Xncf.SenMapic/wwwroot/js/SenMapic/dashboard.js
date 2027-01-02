new Vue({
    el: '.senmapic-dashboard',
    data() {
        return {
            refreshTimer: null,
            summary: {
                totalTasks: 0,
                runningTasks: 0,
                waitingTasks: 0,
                completedTasks: 0,
                stoppedTasks: 0,
                failedTasks: 0,
                crawledPages: 0
            },
            recentTasks: []
        }
    },
    computed: {
        overviewCards() {
            return [
                { label: this.translate('SenMapic.Dashboard.TotalTasks'), value: this.summary.totalTasks, icon: 'el-icon-document', color: 'blue' },
                { label: this.translate('SenMapic.Dashboard.RunningTasks'), value: this.summary.runningTasks, icon: 'el-icon-loading', color: 'orange' },
                { label: this.translate('SenMapic.Dashboard.CompletedTasks'), value: this.summary.completedTasks, icon: 'el-icon-circle-check', color: 'green' },
                { label: this.translate('SenMapic.Dashboard.CrawledPages'), value: this.summary.crawledPages, icon: 'el-icon-collection', color: 'purple' }
            ]
        },
        statusItems() {
            return [
                { key: 'running', label: this.translate('SenMapic.Dashboard.RunningTasks'), value: this.summary.runningTasks, icon: 'el-icon-loading', color: '#e6a23c' },
                { key: 'waiting', label: this.translate('SenMapic.Dashboard.WaitingTasks'), value: this.summary.waitingTasks, icon: 'el-icon-time', color: '#909399' },
                { key: 'completed', label: this.translate('SenMapic.Dashboard.CompletedTasks'), value: this.summary.completedTasks, icon: 'el-icon-circle-check', color: '#67c23a' },
                { key: 'stopped', label: this.translate('SenMapic.Dashboard.StoppedTasks'), value: this.summary.stoppedTasks, icon: 'el-icon-video-pause', color: '#409eff' },
                { key: 'failed', label: this.translate('SenMapic.Dashboard.FailedTasks'), value: this.summary.failedTasks, icon: 'el-icon-circle-close', color: '#f56c6c' }
            ]
        },
        workflowSteps() {
            const translations = window.senMapicDashboardTranslations || {}
            return [
                { number: '01', icon: 'el-icon-edit-outline', title: translations['SenMapic.Dashboard.StepOneTitle'], description: translations['SenMapic.Dashboard.StepOneDescription'] },
                { number: '02', icon: 'el-icon-share', title: translations['SenMapic.Dashboard.StepTwoTitle'], description: translations['SenMapic.Dashboard.StepTwoDescription'] },
                { number: '03', icon: 'el-icon-data-analysis', title: translations['SenMapic.Dashboard.StepThreeTitle'], description: translations['SenMapic.Dashboard.StepThreeDescription'] }
            ]
        }
    },
    mounted() {
        this.loadSummary()
        this.refreshTimer = window.setInterval(this.loadSummary, 15000)
    },
    beforeDestroy() {
        if (this.refreshTimer) window.clearInterval(this.refreshTimer)
    },
    methods: {
        translate(key) {
            const translations = window.senMapicDashboardTranslations || {}
            return translations[key] || ncfT(key)
        },
        async loadSummary() {
            try {
                const response = await service.get('/Admin/SenMapic/Dashboard?handler=Summary')
                this.summary = response.data.data
                this.recentTasks = response.data.data.recentTasks || []
            } catch (error) {
                console.warn('Unable to load SenMapic dashboard statistics.', error)
            }
        },
        statusWidth(value) {
            return `${this.summary.totalTasks ? Math.max(value ? 2 : 0, value / this.summary.totalTasks * 100) : 0}%`
        },
        statusText(status) {
            const keys = {
                '-1': 'SenMapic.Status.Error',
                '0': 'SenMapic.Status.Waiting',
                '1': 'SenMapic.Status.Running',
                '2': 'SenMapic.Status.Completed',
                '3': 'SenMapic.Status.Stopped'
            }
            return this.translate(keys[String(status)] || 'SenMapic.Status.Unknown')
        },
        statusType(status) {
            return ({ '-1': 'danger', '0': 'info', '1': 'warning', '2': 'success', '3': 'info' })[String(status)] || 'info'
        },
        formatDate(value) {
            if (!value) return '-'
            const date = new Date(value)
            return Number.isNaN(date.getTime()) ? value : date.toLocaleString()
        },
        navigateTo(path) {
            const uid = document.querySelector('.senmapic-dashboard')?.dataset.moduleUid
            window.location.href = `${path}?uid=${encodeURIComponent(uid || '')}`
        },
        openTask(task) {
            const uid = document.querySelector('.senmapic-dashboard')?.dataset.moduleUid
            window.location.href = `/Admin/SenMapic/Task/Detail?id=${encodeURIComponent(task.id)}&uid=${encodeURIComponent(uid || '')}`
        }
    }
})
