new Vue({
    el: '.admin-site',
    data() {
        return {
            loading: false,
            tableData: [],
            selectedTasks: [],
            currentPage: 1,
            pageSize: 20,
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
    computed: {
        pagedTasks() {
            const start = (this.currentPage - 1) * this.pageSize
            return this.tableData.slice(start, start + this.pageSize)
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
                this.selectedTasks = []
                this.currentPage = Math.min(this.currentPage, Math.max(1, Math.ceil(this.tableData.length / this.pageSize)))
                this.$nextTick(() => this.$refs.taskTable?.clearSelection())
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
        handleCurrentChange(page) {
            this.currentPage = page
        },
        handleSizeChange(size) {
            this.pageSize = size
            this.currentPage = 1
        },
        handleSelectionChange(selection) {
            this.selectedTasks = selection
        },
        isTaskSelectable(row) {
            return row.status !== 1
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
                await this.$confirm(ncfT('SenMapic.Message.ConfirmDeleteTaskWithFiles'), ncfT('SenMapic.Common.Prompt'), {
                    type: 'warning'
                })
                await service.post(`/Admin/SenMapic/Task/Index?handler=Delete&id=${row.id}`)
                this.$message.success(ncfT('SenMapic.Message.DeleteSucceeded'))
                this.getList()
            } catch (error) {
                if (error !== 'cancel' && error !== 'close') {
                    this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.DeleteFailed'))
                }
            }
        },
        async handleDeleteSelected() {
            const ids = this.selectedTasks.map(task => task.id)
            if (!ids.length) return
            if (ids.length > 100) {
                this.$message.warning(ncfT('SenMapic.Message.InvalidTaskSelection'))
                return
            }

            try {
                await this.$confirm(
                    `${ncfT('SenMapic.Message.ConfirmDeleteSelectedTasksWithFiles')} (${ids.length})`,
                    ncfT('SenMapic.Common.Prompt'),
                    { type: 'warning', confirmButtonText: ncfT('SenMapic.Task.DeleteSelected') }
                )
                await service.post('/Admin/SenMapic/Task/Index?handler=DeleteSelected', { ids })
                this.$message.success(ncfT('SenMapic.Message.DeleteSucceeded'))
                this.$refs.taskTable.clearSelection()
                await this.getList()
            } catch (error) {
                if (error !== 'cancel' && error !== 'close') {
                    this.$message.error(error.response?.data?.message || ncfT('SenMapic.Message.DeleteFailed'))
                }
            }
        }
    }
})
