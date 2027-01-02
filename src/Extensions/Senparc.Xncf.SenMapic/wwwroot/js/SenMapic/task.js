new Vue({
    el: '.admin-site',
    data() {
        return {
            loading: false,
            tableData: [],
            dialogVisible: false,
            dialogTitle: '',
            form: {
                name: '',
                startUrl: '',
                maxThread: 4,
                maxBuildMinutes: 10,
                maxDeep: 5,
                maxPageCount: 500,
                saveHtmlToAppData: false,
                startImmediately: false
            },
            rules: {
                name: [
                    { required: true, message: ncfT('SenMapic.Validation.EnterTaskName'), trigger: 'blur' }
                ],
                startUrl: [
                    { required: true, message: ncfT('SenMapic.Validation.EnterStartUrl'), trigger: 'blur' }
                ]
            }
        }
    },
    created() {
        this.getList()
    },
    methods: {
        getStatusType(status) {
            const statusMap = {
                '-1': 'danger',  // Error
                '0': 'info',     // Waiting
                '1': 'warning',  // Running
                '2': 'success',  // Completed
                '3': 'info'      // Stopped
            }
            return statusMap[status]
        },
        getStatusText(status) {
            const statusMap = {
                '-1': ncfT('SenMapic.Status.Error'),
                '0': ncfT('SenMapic.Status.Waiting'),
                '1': ncfT('SenMapic.Status.Running'),
                '2': ncfT('SenMapic.Status.Completed'),
                '3': ncfT('SenMapic.Status.Stopped')
            }
            const localizedStatuses = window.senMapicTaskStatusLabels || {}
            return localizedStatuses[String(status)] || statusMap[String(status)] || ncfT('SenMapic.Status.Unknown')
        },
        async getList() {
            this.loading = true
            try {
                const res = await service.get('/Admin/SenMapic/Task/Index?handler=List')
                this.tableData = res.data.data
            } catch (error) {
                this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.LoadTasksFailed'))
            } finally {
                this.loading = false
            }
        },
        handleAdd() {
            this.dialogTitle = ncfT('SenMapic.Task.Create')
            this.dialogVisible = true
            this.form = {
                name: '',
                startUrl: '',
                maxThread: 4,
                maxBuildMinutes: 10,
                maxDeep: 5,
                maxPageCount: 500,
                saveHtmlToAppData: false,
                startImmediately: false
            }
        },
        async handleSubmit() {
            this.$refs.form.validate(async (valid) => {
                if (valid) {
                    try {
                        await service.post('/Admin/SenMapic/Task/Index?handler=Create', this.form)
                        this.$message.success(ncfT('SenMapic.Message.CreateSucceeded'))
                        this.dialogVisible = false
                        this.getList()
                    } catch (error) {
                        this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.CreateFailed'))
                    }
                }
            })
        },
        async handleStart(row) {
            try {
                await service.post(`/Admin/SenMapic/Task/Index?handler=Start&id=${row.id}`)
                this.$message.success(ncfT('SenMapic.Message.TaskStarted'))
                this.getList()
            } catch (error) {
                this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.StartFailed'))
            }
        },
        handleDetail(row) {
            const query = new URLSearchParams(window.location.search)
            const hashQuery = window.location.hash.split('?')[1]
            const uid = query.get('uid') || (hashQuery ? new URLSearchParams(hashQuery).get('uid') : null)
            const parameters = new URLSearchParams({ id: row.id })
            if (uid) parameters.set('uid', uid)
            window.location.href = `/Admin/SenMapic/Task/Detail?${parameters.toString()}`
        },
        async handleDelete(row) {
            try {
                await this.$confirm(ncfT('SenMapic.Message.ConfirmDeleteTask'), ncfT('SenMapic.Common.Prompt'), {
                    type: 'warning'
                })
                await service.post(`/Admin/SenMapic/Task/Index?handler=Delete&id=${row.id}`)
                this.$message.success(ncfT('SenMapic.Message.DeleteSucceeded'))
                this.getList()
            } catch (error) {
                if (error !== 'cancel') {
                    this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.DeleteFailed'))
                }
            }
        }
    }
})
