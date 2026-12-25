(function () {
    const root = document.getElementById('pivot-page-editor');
    if (!root || typeof Vue === 'undefined') return;
    const token = root.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

    new Vue({
        el: root,
        data: {
            loading: false,
            saving: false,
            submitting: false,
            publishing: false,
            revision: 0,
            definition: { pageKey: root.dataset.pageKey || '', title: root.dataset.title || '', parameters: [], nodes: [] },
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
            nodes() { return this.definition.nodes || []; },
            selected() { return this.nodes.find(node => node.id === this.selectedId); },
            functionNodes() { return this.nodes.filter(node => node.type === 'Function'); },
            functionValue: {
                get() { return this.selected ? (this.selected.moduleUid || '') + '|' + (this.selected.functionKey || '') : ''; },
                set() {}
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
                    } catch (_) { /* preserve the last valid binding while typing */ }
                }
            },
            columnsText: {
                get() { return JSON.stringify((this.selected && this.selected.columns) || [], null, 2); },
                set(value) {
                    if (!this.selected) return;
                    try { this.selected.columns = JSON.parse(value || '[]'); } catch (_) { /* wait for valid JSON */ }
                }
            }
        },
        created() {
            this.load();
            this.loadFunctions();
        },
        methods: {
            async load() {
                this.loading = true;
                try {
                    const response = await fetch(root.dataset.definitionUrl, { credentials: 'same-origin' });
                    const body = await response.json();
                    this.definition = JSON.parse(body.definitionJson || '{}');
                    this.definition.nodes = this.definition.nodes || [];
                    this.definition.parameters = this.definition.parameters || [];
                    this.revision = Number(body.revision || 0);
                } catch (error) {
                    this.$message.error(error.message || '页面定义加载失败');
                } finally { this.loading = false; }
            },
            async loadFunctions() {
                try {
                    const response = await fetch(root.dataset.functionsUrl, { credentials: 'same-origin' });
                    this.functions = await response.json();
                } catch (error) {
                    this.$message.error(error.message || 'Function 目录加载失败');
                }
            },
            addNode(type) {
                const node = this.createNode(type);
                this.definition.nodes.push(node);
                this.select(node);
            },
            addFunction() {
                const node = this.createNode('Function');
                const first = this.functions[0];
                if (first) {
                    node.moduleUid = first.moduleUid;
                    node.functionKey = first.functionKey;
                    node.requiredScope = ['Tenant'];
                }
                this.definition.nodes.push(node);
                this.select(node);
            },
            createNode(type) {
                const id = type.toLowerCase() + '-' + Date.now() + '-' + Math.floor(Math.random() * 1000);
                const node = { id: id, type: type, children: [], properties: {}, columns: [] };
                if (type === 'Text') node.text = '请输入文本';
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
            select(node) { this.selectedId = node.id; },
            removeNode(index) {
                const removed = this.definition.nodes.splice(index, 1)[0];
                if (removed && removed.id === this.selectedId) this.selectedId = '';
            },
            dropNode(index) {
                if (this.dragType) {
                    const node = this.createNode(this.dragType);
                    this.definition.nodes.splice(index, 0, node);
                    this.select(node);
                    this.dragType = '';
                    return;
                }
                if (this.dragIndex < 0 || this.dragIndex === index) return;
                const moved = this.definition.nodes.splice(this.dragIndex, 1)[0];
                this.definition.nodes.splice(index > this.dragIndex ? index - 1 : index, 0, moved);
                this.dragIndex = -1;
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
            serialized() {
                return JSON.stringify(this.definition, null, 2);
            },
            async save() {
                this.saving = true;
                try {
                    const response = await fetch(root.dataset.saveUrl, {
                        method: 'POST',
                        credentials: 'same-origin',
                        headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                        body: JSON.stringify({ pageKey: this.definition.pageKey, definitionJson: this.serialized() })
                    });
                    const body = await response.json();
                    if (!response.ok || !body.success) throw new Error(body.errorMessage || '保存失败');
                    this.revision = body.data.revision;
                    this.$message.success('草稿已保存，请提交 ChangeSet 审批。');
                } catch (error) { this.$message.error(error.message || '保存失败'); }
                finally { this.saving = false; }
            },
            async transition(url, label, state) {
                if (!this.revision) { this.$message.warning('请先保存草稿。'); return; }
                this[state] = true;
                try {
                    const response = await fetch(url + '&revision=' + encodeURIComponent(this.revision), {
                        method: 'POST', credentials: 'same-origin',
                        headers: { 'RequestVerificationToken': token }
                    });
                    const body = await response.json();
                    if (!response.ok || !body.success) throw new Error(body.errorMessage || label + '失败');
                    this.$message.success(label + '成功');
                } catch (error) { this.$message.error(error.message || label + '失败'); }
                finally { this[state] = false; }
            },
            submit() { this.transition(root.dataset.submitUrl, '提交审批', 'submitting'); },
            publish() { this.transition(root.dataset.publishUrl, '发布', 'publishing'); },
            importJson() {
                try {
                    const parsed = JSON.parse(this.jsonText);
                    if (!parsed.pageKey || !Array.isArray(parsed.nodes)) throw new Error('JSON 缺少 pageKey 或 nodes');
                    this.definition = parsed;
                    this.showJson = false;
                    this.selectedId = '';
                } catch (error) { this.$message.error(error.message || 'JSON 无效'); }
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
