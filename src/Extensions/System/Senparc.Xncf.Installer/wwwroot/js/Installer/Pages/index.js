var app = new Vue({
    el: '#app',
    data: {
        isExpanded: false,
        installStarted: false,
        installConfirmationVisible: false,
        optionsModelList: [],
        preferredCulture: (window.ncfInstallPage && window.ncfInstallPage.currentCulture) || 'zh-CN',
        installOptions: {
            systemName: "",
            adminUserName: "",
            dbConnectionString: "",
            needModelList: null,
            preferredCulture: (window.ncfInstallPage && window.ncfInstallPage.currentCulture) || 'zh-CN'
        }
    },
    methods: {
        toggleInfo() {
            this.isExpanded = !this.isExpanded;
        },
        switchLanguage(culture) {
            if (!culture || culture === this.preferredCulture) {
                return;
            }
            if (typeof ncfSetInstallCultureCookie === 'function') {
                ncfSetInstallCultureCookie(culture);
            }
            window.location.reload();
        },
        applyOptions(data) {
            if (!data) {
                return;
            }

            this.installOptions.systemName = data.systemName || "";
            this.installOptions.adminUserName = data.adminUserName || "";
            this.installOptions.dbConnectionString = data.dbConnectionString || "";
            this.optionsModelList = (data.needModelList || []).map(item => {
                var normalizedItem = Object.assign({}, item, {
                    menuName: item.menuName || item.MenuName || item.name || item.Name || item.uid || item.Uid,
                    uid: item.uid || item.Uid,
                    version: item.version || item.Version,
                    selectedByDefault: typeof item.selectedByDefault === 'boolean'
                        ? item.selectedByDefault
                        : item.SelectedByDefault,
                    isRequired: typeof item.isRequired === 'boolean' ? item.isRequired : item.IsRequired
                });
                return normalizedItem;
            });
            this.installOptions.needModelList = this.optionsModelList
                .filter(item => item.selectedByDefault)
                .map(item => item.uid);
            this.installOptions.preferredCulture = this.preferredCulture;
        },
        moduleLabel(item) {
            return item && (item.menuName || item.name || item.uid) || "";
        },
        initOptions() {
            var defaultOptions = window.ncfInstallPage && window.ncfInstallPage.defaultOptions;
            if (defaultOptions) {
                console.log('[NCF Installer] Loaded default install options from page.', defaultOptions);
                this.applyOptions(defaultOptions);
                return;
            }

            axios.get("/Install/Index?handler=DefaultOptions")
                .then(response => {
                    var payload = response.data || {};
                    var result = payload.result || payload;
                    var data = result.data || result;
                    console.log('[NCF Installer] Loaded default install options.', data);
                    this.applyOptions(data);
                })
                .catch(error => {
                    console.error((window.ncfInstallI18n && window.ncfInstallI18n.loadOptionsFailed) || 'Failed to load installation options:', error);
                });
        },
        submit() {
            if (this.installStarted) {
                this.$message({
                    message: (window.ncfInstallI18n && window.ncfInstallI18n.started) || 'Installation is already running, please wait.',
                    type: 'info',
                    showClose: true
                });
                return false;
            }

            if (this.installConfirmationVisible) {
                return false;
            }

            var i18n = window.ncfInstallI18n || {};
            this.installConfirmationVisible = true;

            this.$confirm(
                i18n.startConfirmDetail || 'This page will expire after installation.',
                i18n.startConfirm || 'Start installation?',
                {
                    confirmButtonText: i18n.confirmButtonText || 'Install now',
                    cancelButtonText: i18n.cancelButtonText || 'Cancel',
                    type: 'warning',
                    closeOnClickModal: false,
                    distinguishCancelAndClose: true
                })
                .then(() => {
                    this.installConfirmationVisible = false;
                    this.startInstallation();
                })
                .catch(action => {
                    this.installConfirmationVisible = false;
                    if (action !== 'cancel' && action !== 'close') {
                        console.error('Failed to display the installation confirmation:', action);
                    }
                });

            return false;
        },
        startInstallation() {
            if (this.installStarted) {
                return false;
            }

            this.installStarted = true;
            this.installOptions.preferredCulture = this.preferredCulture;
            console.log('[NCF Installer] Starting install with culture:', this.installOptions.preferredCulture);

            axios.post("/Install/Index", this.installOptions, {
                headers: {
                    RequestVerificationToken: document.querySelector('input[name="__RequestVerificationToken"]').value
                },
            }).then(res => {
                document.getElementById('app').innerHTML = res.data;
            }).catch(error => {
                this.installStarted = false;
                var detail = error.response && typeof error.response.data === 'string'
                    ? error.response.data
                    : error.message;
                document.getElementById('app').textContent = ((window.ncfInstallI18n && window.ncfInstallI18n.failedPrefix) || 'Install failed:') + ' ' + detail;
            });
            return true;
        }
    },
    mounted() {
        this.initOptions();
    }
})