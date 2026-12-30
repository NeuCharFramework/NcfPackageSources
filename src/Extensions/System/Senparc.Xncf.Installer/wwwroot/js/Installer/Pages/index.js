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
                initializeSuccessCredentials();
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
});

function installSecretMessage(message, type) {
    if (typeof app !== 'undefined' && app.$message) {
        app.$message({
            message: message,
            type: type,
            showClose: true
        });
    }
}

function initializeSuccessCredentials() {
    document.querySelectorAll('[data-secret]').forEach(function (container) {
        var secret = container.getAttribute('data-secret') || '';
        var masked = container.getAttribute('data-masked') || '';
        var input = container.querySelector('.ncf-install-secret-input');
        var toggleButton = container.querySelector('[data-secret-action="toggle"]');
        var copyButton = container.querySelector('[data-secret-action="copy"]');
        var visible = false;
        var i18n = window.ncfInstallI18n || {};

        if (!input || !toggleButton || !copyButton) {
            return;
        }

        function render() {
            input.value = visible ? secret : masked;
            toggleButton.title = visible ? (i18n.passwordHide || '') : (i18n.passwordShow || '');
            toggleButton.setAttribute('aria-label', toggleButton.title);
        }

        toggleButton.addEventListener('click', function () {
            visible = !visible;
            render();
        });

        copyButton.addEventListener('click', function () {
            var fallbackCopy = function () {
                var helper = document.createElement('textarea');
                helper.value = secret;
                helper.setAttribute('readonly', '');
                helper.style.position = 'fixed';
                helper.style.opacity = '0';
                document.body.appendChild(helper);
                helper.select();
                var copied = document.execCommand('copy');
                document.body.removeChild(helper);
                if (!copied) {
                    throw new Error('The browser rejected the fallback clipboard operation.');
                }
            };

            var copyOperation = navigator.clipboard && navigator.clipboard.writeText
                ? navigator.clipboard.writeText(secret)
                : Promise.resolve().then(fallbackCopy);

            copyOperation
                .then(function () {
                    installSecretMessage(i18n.passwordCopied || 'Copied.', 'success');
                })
                .catch(function (error) {
                    console.error('[NCF Installer] Failed to copy the administrator password.', error);
                    installSecretMessage(i18n.passwordCopyFailed || 'Copy failed.', 'error');
                });
        });

        render();
    });
}

document.addEventListener('DOMContentLoaded', initializeSuccessCredentials);