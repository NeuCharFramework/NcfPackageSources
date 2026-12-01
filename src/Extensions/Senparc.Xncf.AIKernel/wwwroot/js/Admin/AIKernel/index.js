document.documentElement.classList.add('aikernel-page');

function emptyCapabilityProfile() {
    return {
        inputModalities: [],
        outputModalities: [],
        features: [],
        maxInputBytes: null,
        maxAudioSeconds: null,
        contextWindowTokens: null,
        languages: []
    };
}

var app = new Vue({
    el: "#app",
    data() {
        return {
            page: {
                page: 1,
                size: 10
            },
            tableLoading: true,
            tableData: [],
            keyword: "",
            stats: { totalCalls: 0, successCount: 0, errorCount: 0, totalTokens: 0, averageDurationMs: 0 },
            neuCharAiModelList: [
                "text-davinci-003",
                "gpt-4",
                "text-embedding-ada-002",
                "gpt-35-turbo",
                "gpt-35-turbo-instruct",
                "dall-e-3",
                "DeepSeek-R1"
            ],
            deepSeekModelList: [
                "deepseek-chat",
                "deepseek-coder"
            ],
            capabilityInputOptions: [
                { value: 'Text', label: '文本' },
                { value: 'Image', label: '图片' },
                { value: 'Audio', label: '音频' },
                { value: 'Video', label: '视频' },
                { value: 'File', label: '文件' }
            ],
            capabilityOutputOptions: [
                { value: 'Text', label: '文本' },
                { value: 'Image', label: '图片' },
                { value: 'Audio', label: '音频' },
                { value: 'Embedding', label: '向量' },
                { value: 'StructuredData', label: '结构化数据' }
            ],
            capabilityFeatureOptions: [
                { value: 'Streaming', label: '流式输出' },
                { value: 'ToolCalling', label: '工具调用' },
                { value: 'StructuredOutput', label: '结构化输出' },
                { value: 'AudioTranscription', label: '音频转写' },
                { value: 'Timestamps', label: '时间戳' },
                { value: 'SpeakerDiarization', label: '说话人识别' },
                { value: 'LongContext', label: '长上下文' },
                { value: 'BatchProcessing', label: '批处理' }
            ],
            addFormDialogVisible: false,
            neuCharFormDialogVisible: false, //Legacy comment translated to English.
            addForm: {
                alias: "",
                "modelId": "",
                "deploymentName": "",
                "endpoint": "",
                "aiPlatform": '4',
                "configModelType": '1',
                "organizationId": "",
                "apiKey": "",
                "apiKeyConfigured": false,
                "apiVersion": "",
                "note": "",
                "capabilityProfileJson": "",
                "maxToken": 0,
            },
            addCapabilityProfile: emptyCapabilityProfile(),
            neuCharForm: { //Legacy comment translated to English.
                developerId: "",
                apiKey: ""
            },
            editFormDialogVisible: false,
            editForm: {
                alias: "",
                "modelId": "",
                "deploymentName": "",
                "endpoint": "",
                "aiPlatform": '4',
                "configModelType": '1',
                "organizationId": "",
                "apiKey": "",
                "apiKeyConfigured": false,
                "apiVersion": "",
                "note": "",
                "capabilityProfileJson": "",
                "maxToken": 0,
                "show": true
            },
            editCapabilityProfile: emptyCapabilityProfile(),
            total: 0,
            addRules: {
                alias: [
                    { required: true, message: ncfT('AIKernel.Vector.AliasRequired'), trigger: 'change' }
                ],
                aiPlatform: [
                    { required: true, message: ncfT('AIKernel.Model.PlatformRequired'), trigger: 'change' }
                ],
                configModelType: [
                    { required: true, message: ncfT('AIKernel.Model.TypeRequired'), trigger: 'change' }
                ],
                modelId: [
                    { required: true, message: ncfT('AIKernel.Vector.ModelNameRequired'), trigger: 'blur' }
                ],
                deploymentName: [
                    { required: true, message: ncfT('AIKernel.Model.DeploymentRequired'), trigger: 'blur' }
                ],
                apiVersion: [
                    { required: true, message: ncfT('AIKernel.Model.ApiVersionRequired'), trigger: 'blur' }
                ],
                apiKey: [
                    { required: true, message: ncfT('AIKernel.Model.ApiKeyRequired'), trigger: 'blur' }
                ],
                endpoint: [
                    { required: true, message: ncfT('AIKernel.Model.EndpointRequired'), trigger: 'blur' }
                ],
                organizationId: [
                    { required: true, message: ncfT('AIKernel.Model.OrganizationRequired'), trigger: 'blur' }
                ]
            },
            neuCharRules: { //Legacy comment translated to English.
                developerId: [
                    { required: true, message: ncfT('AIKernel.Model.DeveloperIdRequired'), trigger: 'blur' }
                ],
                apiKey: [
                    { required: true, message: ncfT('AIKernel.Model.ApiKeyRequired'), trigger: 'blur' }
                ]
            },
            editRules: {
                alias: [
                    { required: true, message: ncfT('AIKernel.Vector.AliasRequired'), trigger: 'change' }
                ],
                aiPlatform: [
                    { required: true, message: ncfT('AIKernel.Model.PlatformRequired'), trigger: 'change' }
                ],
                configModelType: [
                    { required: true, message: ncfT('AIKernel.Model.TypeRequired'), trigger: 'change' }
                ],
                modelId: [
                    { required: true, message: ncfT('AIKernel.Vector.ModelNameRequired'), trigger: 'blur' }
                ],
                deploymentName: [
                    { required: true, message: ncfT('AIKernel.Model.DeploymentRequired'), trigger: 'blur' }
                ],
                apiVersion: [
                    { required: true, message: ncfT('AIKernel.Model.ApiVersionRequired'), trigger: 'blur' }
                ],
                endpoint: [
                    { required: true, message: ncfT('AIKernel.Model.EndpointRequired'), trigger: 'blur' }
                ]
            }
        }
    },
    mounted() {
        //wait page load  
        setTimeout(async () => {
            await this.init();
        }, 100)
    },
    methods: {
        getSelectableModelList(defaultModelList, currentModelId) {
            const modelList = [...defaultModelList];
            if (currentModelId && !modelList.includes(currentModelId)) {
                modelList.unshift(currentModelId);
            }
            return modelList;
        },
        async init() {
            await Promise.all([this.getDataList(), this.loadStats()]);
        },
        async loadStats() {
            try {
                await service.post('/api/Senparc.Xncf.AIKernel/AITokenMonitorAppService/Xncf.AIKernel_AITokenMonitorAppService.GetStatsAsync', {})
                    .then(res => {
                        this.stats = (res.data && res.data.data) || this.stats;
                    });
            } catch (e) {
                console.error("loadStats error", e);
            }
        },
        search() {
            this.page.page = 1;
            this.getDataList();
        },
        formatNumber(value) {
            return Number(value || 0).toLocaleString();
        },
        usageShare(row) {
            const totals = this.tableData
                .map(r => (r.usage && r.usage.totalTokens) || 0)
                .concat([1]);
            const max = Math.max.apply(null, totals);
            const total = (row.usage && row.usage.totalTokens) || 0;
            return Math.max(1, Math.round(total / max * 100));
        },
        async handleSizeChange(val) {
            this.page.size = val;
            await this.getDataList();
        },
        async handleCurrentChange(val) {
            this.page.page = val;
            await this.getDataList();
        },
        async getDataList() {
            this.tableLoading = true
            await service.post('/api/Senparc.Xncf.AIKernel/AIModelAppService/Xncf.AIKernel_AIModelAppService.GetPagedListAsync', {
                "page": this.page.page,
                "size": this.page.size,
                "alias": this.keyword || undefined,
            })
                .then(res => {
                    console.log(res)
                    this.tableData = res.data.data.data;
                    this.total = res.data.data.total;
                    this.tableLoading = false
                })
        },
        addModel() {
            this.addFormDialogVisible = true;
        },
        addNeuCharModel() {
            this.neuCharFormDialogVisible = true; //Legacy comment translated to English.
        },
        async copyInfo(key) {
            let copied = false
            try {
                if (window.isSecureContext && navigator.clipboard && navigator.clipboard.writeText) {
                    await navigator.clipboard.writeText(key)
                    copied = true
                }
            } catch (error) {
                console.warn('Clipboard API is unavailable, using the compatibility fallback.', error)
            }

            if (!copied) {
                const input = document.createElement('textarea')
                input.setAttribute('readonly', 'readonly')
                input.value = key
                input.style.position = 'fixed'
                input.style.opacity = '0'
                document.body.appendChild(input)
                input.select()
                input.setSelectionRange(0, key.length)
                try {
                    copied = document.execCommand('copy')
                } finally {
                    input.remove()
                }
            }

            if (copied) {
                this.$message.success(ncfT('AIKernel.Vector.CopySuccess', key.slice(-4)))
            } else {
                this.$message.error(ncfT('AIKernel.Vector.CopyFailed'))
            }
        },
        async addModelSubmit() {
            this.$refs.addForm.validate(async (valid) => {
                if (valid) {
                    this.addForm.capabilityProfileJson = this.serializeCapabilityProfile(this.addCapabilityProfile)
                    this.addForm.aiPlatform = parseInt(this.addForm.aiPlatform)
                    this.addForm.configModelType = parseInt(this.addForm.configModelType)
                    this.addForm.maxToken = parseInt(this.addForm.maxToken)
                    await service.post('/api/Senparc.Xncf.AIKernel/AIModelAppService/Xncf.AIKernel_AIModelAppService.CreateAsync', {
                        ...this.addForm
                    }
                    ).then(res => {
                        this.$message({
                            type: res.data.success ? 'success' : 'error',
                            message: res.data.success ? ncfT('AIKernel.Vector.AddSuccess') : ncfT('AIKernel.Vector.AddFailed')
                        });
                        if (res.data.success) {
                            this.getDataList()
                            this.loadStats()
                            this.clearAddForm()
                            this.addFormDialogVisible = false;
                        }
                    })
                } else {
                    return false;
                }
            });
        },
        async addNeuCharModelSubmit() {
            this.$refs.neuCharForm.validate(async (valid) => {
                if (valid) {
                    await service.post('/api/Senparc.Xncf.AIKernel/AIModelAppService/Xncf.AIKernel_AIModelAppService.UpdateNeuCharModels', {
                        developerId: this.neuCharForm.developerId,
                        apiKey: this.neuCharForm.apiKey
                    }).then(res => {
                        if (res.data.success) {
                            this.$message({
                                type: 'success',
                                message: res.data.data // display success message from res.data.data  
                            });
                            this.getDataList()
                            this.loadStats()
                            this.clearNeuCharForm()
                            this.neuCharFormDialogVisible = false;
                        } else {
                            this.$message({
                                type: 'error',
                                message: res.data.errorMessage
                            });
                        }
                    })
                } else {
                    return false;
                }
            });
        },
        clearAddForm() {
            this.addForm = {
                "alias": "",
                "modelId": "",
                "deploymentName": "",
                "endpoint": "",
                "aiPlatform": '4',
                "configModelType": '1',
                "organizationId": "",
                "apiKey": "",
                "apiVersion": "",
                "note": "",
                "capabilityProfileJson": "",
                "maxToken": 0,
            }
            this.addCapabilityProfile = emptyCapabilityProfile()
        },
        clearNeuCharForm() { //Legacy comment translated to English.
            this.neuCharForm = {
                developerId: "",
                apiKey: ""
            }
        },
        clearEditForm() {
            this.editForm = {
                "alias": "",
                "modelId": "",
                "deploymentName": "",
                "endpoint": "",
                "aiPlatform": '4',
                "configModelType": '1',
                "organizationId": "",
                "apiKey": "",
                "apiVersion": "",
                "note": "",
                "capabilityProfileJson": "",
                "maxToken": 0,
                "show": true
            }
            this.editCapabilityProfile = emptyCapabilityProfile()
        },
        async editModelSubmit() {
            this.$refs.editForm.validate(async (valid) => {
                if (valid) {
                    this.editForm.capabilityProfileJson = this.serializeCapabilityProfile(this.editCapabilityProfile)
                    this.editForm.aiPlatform = parseInt(this.editForm.aiPlatform)
                    this.editForm.configModelType = parseInt(this.editForm.configModelType)
                    this.editForm.maxToken = parseInt(this.editForm.maxToken)
                    // clear empty value  
                    for (const key in this.editForm) {
                        if (this.editForm.hasOwnProperty(key)) {
                            const element = this.editForm[key];
                            if (element === null || element === undefined) {
                                delete this.editForm[key]
                            }
                        }
                    }

                    await service.post('/api/Senparc.Xncf.AIKernel/AIModelAppService/Xncf.AIKernel_AIModelAppService.EditAsync', {
                        ...this.editForm
                    }).then(res => {
                        this.$message({
                            type: res.data.success ? 'success' : 'error',
                            message: res.data.success ? ncfT('AIKernel.Vector.EditSuccess') : ncfT('AIKernel.Vector.EditFailed')
                        });
                        if (res.data.success) {
                            this.clearEditForm()
                            this.getDataList()
                            this.loadStats()
                            this.editFormDialogVisible = false;
                        }
                    })
                } else {
                    return false;
                }
            });
        },
        dateformatter(date) {
            return new Date(date).toLocaleString()
        },
        editModel(row) {
            this.editFormDialogVisible = true;
            this.editForm = {
                ...row,
                aiPlatform: row.aiPlatform.toString(),
                configModelType: row.configModelType.toString()
            };
            this.editCapabilityProfile = this.parseCapabilityProfile(row.capabilityProfileJson);
        },
        parseCapabilityProfile(raw) {
            const profile = emptyCapabilityProfile();
            if (!raw) return profile;
            try {
                const value = typeof raw === 'string' ? JSON.parse(raw) : raw;
                profile.inputModalities = Array.isArray(value.inputModalities) ? value.inputModalities : [];
                profile.outputModalities = Array.isArray(value.outputModalities) ? value.outputModalities : [];
                profile.features = Array.isArray(value.features) ? value.features : [];
                profile.maxInputBytes = Number.isFinite(Number(value.maxInputBytes)) ? Number(value.maxInputBytes) : null;
                profile.maxAudioSeconds = Number.isFinite(Number(value.maxAudioSeconds)) ? Number(value.maxAudioSeconds) : null;
                profile.contextWindowTokens = Number.isFinite(Number(value.contextWindowTokens)) ? Number(value.contextWindowTokens) : null;
                profile.languages = Array.isArray(value.languages) ? value.languages : [];
            } catch (error) {
                console.warn('CapabilityProfileJson 解析失败，将使用空配置。', error);
            }
            return profile;
        },
        serializeCapabilityProfile(profile) {
            const value = profile || emptyCapabilityProfile();
            const hasValues = value.inputModalities.length
                || value.outputModalities.length
                || value.features.length
                || value.languages.length
                || value.maxInputBytes
                || value.maxAudioSeconds
                || value.contextWindowTokens;
            if (!hasValues) return '';
            return JSON.stringify({
                inputModalities: value.inputModalities,
                outputModalities: value.outputModalities,
                features: value.features,
                maxInputBytes: value.maxInputBytes || null,
                maxAudioSeconds: value.maxAudioSeconds || null,
                contextWindowTokens: value.contextWindowTokens || null,
                languages: value.languages
            });
        },
        deleteModel(row) {
            this.$confirm(ncfT('AIKernel.Vector.DeleteConfirm', row.alias), ncfT('AIKernel.Vector.DeleteConfirmTitle'), {
                confirmButtonText: ncfT('AIKernel.Vector.Confirm'),
                cancelButtonText: ncfT('AIKernel.Vector.Cancel'),
                type: 'warning'
            }).then(async () => {
                await service.delete('/api/Senparc.Xncf.AIKernel/AIModelAppService/Xncf.AIKernel_AIModelAppService.DeleteAsync', {
                    params: {
                        id: row.id
                    }
                }).then(async res => {
                    this.$message({
                        type: res.data.success ? 'success' : 'error',
                        message: res.data.success ? ncfT('AIKernel.Vector.DeleteSuccess') : ncfT('AIKernel.Vector.DeleteFailed')
                    });
                    await this.getDataList().then(() => {
                        if (this.tableData.length === 0 && this.page.page > 1) {
                            this.page.page--;
                            this.getDataList();
                        }
                        this.loadStats();
                    })
                })
            }).catch(() => {
                this.$message({
                    type: 'info',
                    message: ncfT('AIKernel.Vector.CancelDelete')
                });
            });
        },
    },
});  
