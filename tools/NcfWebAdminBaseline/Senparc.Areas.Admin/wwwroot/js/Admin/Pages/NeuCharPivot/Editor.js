(function () {
    const root = document.getElementById('pivot-page-editor');
    if (!root || typeof Vue === 'undefined') return;
    const token = root.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    const { readPageResponse } = window.NeuCharPivotUi;
    const matchesPage = key => typeof key === 'string' && key.toLowerCase() === root.dataset.pageKey.toLowerCase();

    new Vue({
        el: root,
        data: {
            loading: false,
            saving: false,
            submitting: false,
            publishing: false,
            revision: 0,
            ready: false,
            invalidMessage: root.dataset.invalid,
            savedDefinition: '',
            status: '',
            changeSetId: '',
            definition: {
                pageKey: root.dataset.pageKey || '',
                title: root.dataset.title || '',
                access: { roleCodes: [], permissionCodes: [], userIds: [] },
                parameters: [],
                nodes: []
            },
            moduleUid: root.dataset.moduleUid || '',
            functions: [],
            selectedId: '',
            dragType: '',
            dragIndex: -1,
            showJson: false,
            jsonText: '',
            palette: [
                { type: 'Stack', label: '垂直布局', description: '按顺序排列组件', icon: 'el-icon-s-operation' },
                { type: 'Grid', label: '网格布局', description: '响应式多列布局', icon: 'el-icon-menu' },
                { type: 'Card', label: '卡片', description: '带边框的内容容器', icon: 'el-icon-tickets' },
                { type: 'Text', label: '文本', description: '安全纯文本', icon: 'el-icon-document' },
                { type: 'Table', label: 'Table', description: '实时 Function 数据表', icon: 'el-icon-s-grid' },
                { type: 'List', label: 'List', description: '实时 Function 列表', icon: 'el-icon-tickets' },
                { type: 'Input', label: 'Input', description: '可提交的字段输入', icon: 'el-icon-edit' },
                { type: 'Button', label: '按钮', description: '触发页面 Function', icon: 'el-icon-s-promotion' },
                { type: 'Alert', label: '提示框', description: '信息、成功、警告或错误', icon: 'el-icon-warning-outline' }
            ]
        },
        computed: {
            busy() { return this.loading || this.saving || this.submitting || this.publishing; },
            dirty() { return this.ready && (this.invalidUserIds || this.serialized() !== this.savedDefinition); },
            invalidUserIds() {
                const ids = this.definition.access?.userIds;
                return !Array.isArray(ids) || ids.some(id => !Number.isInteger(id) || id <= 0 || id > 2147483647);
            },
            canTransition() { return this.ready && !this.busy && !this.dirty && this.revision > 0; },
            canSave() {
                return this.ready && !this.busy && !this.invalidUserIds &&
                    (this.dirty || !['AwaitingApproval', 'Approved', 'Promoted'].includes(this.status));
            },
            canSubmit() { return this.canTransition && ['Draft', 'Planned'].includes(this.status); },
            canPublish() { return this.canTransition && this.status === 'Approved'; },
            nodes() { return this.definition.nodes || []; },
            selected() { return this.findNode(this.nodes, this.selectedId); },
            functionNodes() {
                const result = [];
                this.collectNodes(this.nodes, node => {
                    if (node.type === 'Function') result.push(node);
                });
                return result;
            },
            functionGroups() {
                const groups = {};
                (this.functions || []).forEach(fn => {
                    const key = fn.moduleUid || 'unknown';
                    if (!groups[key]) {
                        groups[key] = {
                            moduleUid: key,
                            moduleName: fn.moduleName || key,
                            functions: []
                        };
                    }
                    groups[key].functions.push(fn);
                });
                return Object.values(groups)
                    .sort((left, right) => {
                        const preferred = this.moduleUid === left.moduleUid ? -1 :
                            this.moduleUid === right.moduleUid ? 1 : 0;
                        return preferred || left.moduleName.localeCompare(right.moduleName);
                    })
                    .map(group => {
                        group.functions.sort((left, right) =>
                            String(left.name || left.functionKey)
                                .localeCompare(String(right.name || right.functionKey)));
                        return group;
                    });
            },
            gridColumns: {
                get() {
                    return this.selected && this.selected.type === 'Grid'
                        ? Number(this.selected.properties.columns || 2)
                        : 2;
                },
                set(value) {
                    if (this.selected && this.selected.type === 'Grid') {
                        this.$set(this.selected.properties, 'columns', Math.min(6, Math.max(1, Number(value) || 2)));
                    }
                }
            },
            functionValue: {
                get() { return this.selected ? (this.selected.moduleUid || '') + '|' + (this.selected.functionKey || '') : ''; },
                set(value) { this.changeFunction(value); }
            },
            accessRoleCodesText: {
                get() { return (this.definition.access?.roleCodes || []).join(', '); },
                set(value) { this.setAccessCodes('roleCodes', value); }
            },
            accessPermissionCodesText: {
                get() { return (this.definition.access?.permissionCodes || []).join(', '); },
                set(value) { this.setAccessCodes('permissionCodes', value); }
            },
            accessUserIdsText: {
                get() { return (this.definition.access?.userIds || []).join(', '); },
                set(value) {
                    if (!this.definition.access) {
                        this.$set(this.definition, 'access', { roleCodes: [], permissionCodes: [], userIds: [] });
                    }
                    const text = String(value || '').trim();
                    const ids = text ? text.split(/[,，]/).map(item => {
                        const id = item.trim();
                        return /^\d+$/.test(id) && Number(id) <= 2147483647 ? Number(id) : id;
                    }) : [];
                    this.$set(this.definition.access, 'userIds', ids);
                }
            },
            selectedFunctionParameters() {
                if (!this.selected || this.selected.type !== 'Function') return [];
                const fn = this.functions.find(item =>
                    item.moduleUid === this.selected.moduleUid &&
                    item.functionKey === this.selected.functionKey);
                return (fn && fn.parameters) || [];
            },
            bindingsText: {
                get() { return JSON.stringify((this.selected && this.selected.bindings) || {}, null, 2); },
                set(value) {
                    if (!this.selected) return;
                    try {
                        const bindings = JSON.parse(value || '{}');
                        if (!bindings || Array.isArray(bindings) || typeof bindings !== 'object') {
                            throw new Error('参数绑定必须是 JSON 对象');
                        }
                        this.$set(this.selected, 'bindings', bindings);
                        Object.keys(bindings).forEach(name => {
                            const binding = bindings[name];
                            if (binding && binding.source === 'PageParameter' &&
                                binding.value && !this.definition.parameters.includes(binding.value)) {
                                this.definition.parameters.push(binding.value);
                            }
                        });
                    } catch (error) { this.showMessage('error', error.message); }
                }
            },
            columnsText: {
                get() { return JSON.stringify((this.selected && this.selected.columns) || [], null, 2); },
                set(value) {
                    if (!this.selected) return;
                    try {
                        const columns = JSON.parse(value || '[]');
                        if (!Array.isArray(columns)) throw new Error(root.dataset.invalid);
                        this.selected.columns = columns;
                    } catch (error) { this.showMessage('error', error.message); }
                }
            }
        },
        created() {
            this.load();
            this.loadFunctions();
        },
        mounted() {
            window.addEventListener('beforeunload', this.confirmLeave);
        },
        beforeDestroy() {
            window.removeEventListener('beforeunload', this.confirmLeave);
        },
        methods: {
            confirmLeave(event) {
                if (!this.dirty && !this.saving) return;
                event.preventDefault();
                event.returnValue = true;
            },
            showMessage(type, message) {
                const text = String(message || '');
                const api = this.$message;
                if (typeof api === 'function') {
                    if (typeof api[type] === 'function') return api[type](text);
                    return api({ type: type, message: text });
                }
                if (api && typeof api[type] === 'function') return api[type](text);
                const elementMessage = window.ELEMENT && window.ELEMENT.Message;
                if (typeof elementMessage === 'function') {
                    if (typeof elementMessage[type] === 'function') return elementMessage[type](text);
                    return elementMessage({ type: type, message: text });
                }
                console.error('[NCF][NeuCharPivotEditor] ' + type + ': ' + text);
            },
            errorMessage(error, fallback) {
                const responseData = error && error.response && error.response.data;
                return (responseData && (
                    responseData.errorMessage ||
                    responseData.msg ||
                    responseData.message)) ||
                    (error && error.message) ||
                    fallback;
            },
            async load() {
                this.loading = true;
                this.ready = false;
                try {
                    const response = await fetch(root.dataset.definitionUrl, { credentials: 'same-origin', cache: 'no-store' });
                    const payload = await readPageResponse(response, '页面定义加载失败');
                    const definition = JSON.parse(payload.definitionJson);
                    if (!matchesPage(definition?.pageKey) || !Array.isArray(definition.nodes) ||
                        !Number.isSafeInteger(payload.revision) || payload.revision < 0) {
                        throw new Error(root.dataset.invalid);
                    }
                    this.definition = definition;
                    this.definition.title ||= payload.title || root.dataset.title;
                    this.normalizeDefinition();
                    this.definition.parameters = this.definition.parameters || [];
                    this.revision = payload.revision;
                    this.status = payload.status || '';
                    this.changeSetId = payload.changeSetId || '';
                    this.selectedId = '';
                    this.savedDefinition = this.serialized();
                    this.ready = true;
                } catch (error) {
                    this.showMessage('error', this.errorMessage(error, '页面定义加载失败'));
                } finally { this.loading = false; }
            },
            async loadFunctions() {
                try {
                    const response = await fetch(root.dataset.functionsUrl, { credentials: 'same-origin' });
                    const payload = await readPageResponse(response, 'Function 目录加载失败');
                    this.functions = Array.isArray(payload)
                        ? payload
                        : (Array.isArray(payload.functions) ? payload.functions : []);
                } catch (error) {
                    this.showMessage('error', this.errorMessage(error, 'Function 目录加载失败'));
                }
            },
            addNode(type) {
                const node = this.createNode(type);
                this.definition.nodes.push(node);
                this.select(node);
                this.$nextTick(() => this.ensureNodeVisible(node.id));
            },
            addFunction() {
                const node = this.createNode('Function');
                const first = this.functionGroups[0]?.functions[0];
                if (first) {
                    node.moduleUid = first.moduleUid;
                    node.functionKey = first.functionKey;
                    node.requiredScope = ['Tenant'];
                }
                this.definition.nodes.push(node);
                this.select(node);
                this.$nextTick(() => this.ensureNodeVisible(node.id));
            },
            createNode(type) {
                const id = type.toLowerCase() + '-' + Date.now() + '-' + Math.floor(Math.random() * 1000);
                const node = { id: id, type: type, children: [], properties: {}, columns: [] };
                if (type === 'Text') node.text = '请输入文本';
                if (type === 'Grid') Object.assign(node.properties, { columns: 2, gap: 12 });
                if (type === 'Card') node.properties.title = '卡片标题';
                if (type === 'Input') Object.assign(node.properties, { name: 'field', label: '字段', placeholder: '请输入' });
                if (type === 'Button') node.properties.label = '提交';
                if (type === 'Alert') Object.assign(node.properties, { message: '这是一个提示', type: 'info' });
                if (type === 'Table') {
                    node.properties.sourceNodeId = '';
                    node.columns = [{ key: 'name', label: '名称', sortable: false }];
                }
                if (type === 'List') Object.assign(node.properties, { sourceNodeId: '', emptyText: '暂无数据' });
                if (type === 'Function') {
                    node.requiredScope = ['Tenant'];
                    node.bindings = {};
                }
                return node;
            },
            select(node) {
                this.selectedId = node.id;
                this.ensureNodeVisible(node.id);
            },
            removeNode(index) {
                const removed = this.definition.nodes.splice(index, 1)[0];
                if (removed && removed.id === this.selectedId) this.selectedId = '';
            },
            beginPaletteDrag(event, type) {
                this.dragType = type;
                if (event && event.dataTransfer) {
                    event.dataTransfer.effectAllowed = 'copy';
                    event.dataTransfer.setData('text/plain', 'palette:' + type);
                }
            },
            beginNodeDrag(event, index) {
                this.dragIndex = index;
                this.dragType = '';
                if (event && event.dataTransfer) {
                    event.dataTransfer.effectAllowed = 'move';
                    event.dataTransfer.setData('text/plain', 'node:' + index);
                }
            },
            clearDrag() {
                this.dragType = '';
                this.dragIndex = -1;
            },
            dropNode(index, event) {
                const transferred = event && event.dataTransfer
                    ? event.dataTransfer.getData('text/plain')
                    : '';
                const paletteType = this.dragType ||
                    (transferred.indexOf('palette:') === 0 ? transferred.slice(8) : '');
                if (paletteType) {
                    const node = this.createNode(paletteType);
                    this.definition.nodes.splice(index, 0, node);
                    this.select(node);
                    this.clearDrag();
                    return;
                }
                const transferredIndex = transferred.indexOf('node:') === 0
                    ? Number(transferred.slice(5))
                    : this.dragIndex;
                if (transferredIndex < 0 || transferredIndex === index) {
                    this.clearDrag();
                    return;
                }
                const moved = this.definition.nodes.splice(transferredIndex, 1)[0];
                this.definition.nodes.splice(index > transferredIndex ? index - 1 : index, 0, moved);
                this.clearDrag();
            },
            dropInto(node, event) {
                const transferred = event && event.dataTransfer
                    ? event.dataTransfer.getData('text/plain')
                    : '';
                const paletteType = this.dragType ||
                    (transferred.indexOf('palette:') === 0 ? transferred.slice(8) : '');
                if (!paletteType || !node || !['Grid', 'Card', 'Stack'].includes(node.type)) {
                    this.clearDrag();
                    return;
                }
                if (!Array.isArray(node.children)) this.$set(node, 'children', []);
                node.children.push(this.createNode(paletteType));
                this.select(node.children[node.children.length - 1]);
                this.clearDrag();
            },
            changeFunction(value) {
                if (!this.selected || !value) return;
                const parts = value.split('|');
                this.$set(this.selected, 'moduleUid', parts[0]);
                this.$set(this.selected, 'functionKey', parts.slice(1).join('|'));
            },
            nodeLabel(node) {
                if (node.type === 'Function') return node.functionKey || 'Function';
                if (node.type === 'Text') return node.text || '文本';
                return node.properties && (node.properties.label || node.properties.message) || node.type;
            },
            updateText(node, event) {
                if (node) this.$set(node, 'text', event.target.innerText || '');
            },
            setSelectedProperty(name, value) {
                if (this.selected) {
                    if (!this.selected.properties) this.$set(this.selected, 'properties', {});
                    this.$set(this.selected.properties, name, value);
                }
            },
            setSelectedId(value) {
                const node = this.selected;
                if (!node || node.id === value) return;
                if (!value.trim() || this.findNode(this.nodes, value)) {
                    this.showMessage('error', root.dataset.invalid);
                    return;
                }
                if (node.type === 'Function') {
                    this.collectNodes(this.nodes, item => {
                        for (const key of ['functionNodeId', 'sourceNodeId']) {
                            if (item.properties?.[key] === node.id) this.$set(item.properties, key, value);
                        }
                    });
                }
                this.$set(node, 'id', value);
                this.selectedId = value;
            },
            setAccessCodes(name, value) {
                if (!this.definition.access) {
                    this.$set(this.definition, 'access', { roleCodes: [], permissionCodes: [], userIds: [] });
                }
                const values = String(value || '')
                    .split(',')
                    .map(item => item.trim())
                    .filter(Boolean);
                this.$set(this.definition.access, name, Array.from(new Set(values)));
            },
            findNode(nodes, id) {
                for (const node of (nodes || [])) {
                    if (node.id === id) return node;
                    const child = this.findNode(node.children, id);
                    if (child) return child;
                }
                return null;
            },
            collectNodes(nodes, callback) {
                (nodes || []).forEach(node => {
                    callback(node);
                    this.collectNodes(node.children, callback);
                });
            },
            normalizeDefinition() {
                this.definition.nodes = this.definition.nodes || [];
                if (!this.definition.access) {
                    this.$set(this.definition, 'access', {
                        roleCodes: [],
                        permissionCodes: [],
                        userIds: []
                    });
                }
                this.definition.access.roleCodes = this.definition.access.roleCodes || [];
                this.definition.access.permissionCodes = this.definition.access.permissionCodes || [];
                this.definition.access.userIds = this.definition.access.userIds || [];
                this.collectNodes(this.definition.nodes, node => {
                    if (!node.properties) this.$set(node, 'properties', {});
                    if (!node.columns) this.$set(node, 'columns', []);
                    if (!node.children) this.$set(node, 'children', []);
                    if (node.type === 'Grid' && !node.properties.columns) {
                        this.$set(node.properties, 'columns', 2);
                    }
                });
            },
            ensureNodeVisible(id) {
                this.$nextTick(() => {
                    const element = document.querySelector('[data-node-id="' + CSS.escape(id) + '"]');
                    if (element) element.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
                });
            },
            serialized() {
                return JSON.stringify(this.definition, null, 2);
            },
            async save() {
                if (!this.canSave) return;
                this.saving = true;
                try {
                    const definitionJson = this.serialized();
                    const response = await fetch(root.dataset.saveUrl, {
                        method: 'POST',
                        credentials: 'same-origin',
                        headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                        body: JSON.stringify({ pageKey: root.dataset.pageKey, definitionJson, expectedRevision: this.revision })
                    });
                    const payload = await readPageResponse(response, root.dataset.saveFailed);
                    if (!Number.isSafeInteger(payload.revision) || payload.revision <= this.revision) {
                        throw new Error(root.dataset.saveFailed);
                    }
                    this.revision = payload.revision;
                    this.status = payload.status;
                    this.changeSetId = payload.changeSetId;
                    this.savedDefinition = definitionJson;
                    this.showMessage('success', root.dataset.saved);
                } catch (error) { this.showMessage('error', this.errorMessage(error, '保存失败')); }
                finally { this.saving = false; }
            },
            async transition(url, state, message) {
                if (this.dirty) { this.showMessage('warning', root.dataset.saveFirst); return; }
                if (state === 'submitting' ? !this.canSubmit : !this.canPublish) return;
                this[state] = true;
                try {
                    const response = await fetch(url + '&revision=' + encodeURIComponent(this.revision), {
                        method: 'POST', credentials: 'same-origin',
                        headers: { 'RequestVerificationToken': token }
                    });
                    const payload = await readPageResponse(response, root.dataset.failed);
                    if (payload.success !== true || !payload.status) throw new Error(root.dataset.failed);
                    this.status = payload.status;
                    this.showMessage('success', payload.message || message);
                } catch (error) { this.showMessage('error', this.errorMessage(error, root.dataset.failed)); }
                finally { this[state] = false; }
            },
            submit() { return this.transition(root.dataset.submitUrl, 'submitting', root.dataset.submitted); },
            publish() { return this.transition(root.dataset.publishUrl, 'publishing', root.dataset.published); },
            importJson() {
                try {
                    const parsed = JSON.parse(this.jsonText);
                    if (!matchesPage(parsed.pageKey) || !Array.isArray(parsed.nodes) ||
                        (parsed.access && ['roleCodes', 'permissionCodes', 'userIds'].some(key =>
                            key in parsed.access && !Array.isArray(parsed.access[key])))) {
                        throw new Error(root.dataset.invalid);
                    }
                    this.definition = parsed;
                    this.normalizeDefinition();
                    this.showJson = false;
                    this.selectedId = '';
                } catch (error) { this.showMessage('error', this.errorMessage(error, 'JSON 无效')); }
            },
            back() {
                window.location.href = '/Admin/NeuCharPivot/Virtual?moduleUid='
                    + encodeURIComponent(root.dataset.moduleUid)
                    + '&pageKey=' + encodeURIComponent(root.dataset.pageKey)
                    + '&uid=' + encodeURIComponent(root.dataset.moduleUid);
            }
        },
        watch: {
            showJson(value) { if (value) this.jsonText = this.serialized(); }
        }
    });
})();
