(function () {
    const root = document.getElementById('pivot-virtual-page');
    if (!root || typeof Vue === 'undefined') return;
    const { readPageResponse } = window.NeuCharPivotUi;

    Vue.component('pivot-node', {
        props: ['node', 'dataMap', 'formValues'],
        computed: {
            gridStyle() {
                const { columns, gap } = this.node.properties || {};
                return {
                    gridTemplateColumns: Number.isInteger(columns) && columns >= 1 && columns <= 6
                        ? `repeat(${columns}, minmax(0, 1fr))` : undefined,
                    gap: Number.isInteger(gap) && gap >= 0 && gap <= 64 ? `${gap}px` : undefined
                };
            },
            output() {
                const sourceId = this.node.type === 'Function'
                    ? this.node.id
                    : (this.node.properties && this.node.properties.sourceNodeId) || this.node.id;
                return this.dataMap[sourceId];
            },
            rows() {
                const value = this.output;
                if (Array.isArray(value)) return value;
                if (value && Array.isArray(value.items)) return value.items;
                return [];
            },
            message() {
                return this.node.properties && (this.node.properties.message || '');
            }
        },
        methods: {
            text(value) {
                return value === null || value === undefined ? '' : String(value);
            },
            invoke() {
                this.$emit('invoke', this.node);
            }
        },
        template: `
            <div v-if="node.type === 'Page' || node.type === 'Stack'"
                 class="pivot-virtual-stack">
                <pivot-node v-for="child in node.children" :key="child.id"
                            :node="child" :data-map="dataMap" :form-values="formValues"
                            @invoke="$emit('invoke', $event)"></pivot-node>
            </div>
            <div v-else-if="node.type === 'Grid'" class="pivot-virtual-grid" :style="gridStyle">
                <pivot-node v-for="child in node.children" :key="child.id"
                            :node="child" :data-map="dataMap" :form-values="formValues"
                            @invoke="$emit('invoke', $event)"></pivot-node>
            </div>
            <el-card v-else-if="node.type === 'Card'" class="pivot-virtual-card" shadow="hover">
                <div slot="header" v-if="node.properties && node.properties.title">{{node.properties.title}}</div>
                <pivot-node v-for="child in node.children" :key="child.id"
                            :node="child" :data-map="dataMap" :form-values="formValues"
                            @invoke="$emit('invoke', $event)"></pivot-node>
            </el-card>
            <div v-else-if="node.type === 'Text'" class="pivot-virtual-text">{{node.text}}</div>
            <div v-else-if="node.type === 'Alert'">
                <el-alert :title="message" :type="(node.properties && node.properties.type) || 'info'"
                          show-icon :closable="false"></el-alert>
            </div>
            <el-form v-else-if="node.type === 'Input'" class="pivot-virtual-input" label-position="top">
                <el-form-item :label="(node.properties && node.properties.label) || (node.properties && node.properties.name)">
                    <el-input v-model="formValues[(node.properties && node.properties.name) || node.id]"
                              :type="(node.properties && node.properties.inputType) || 'text'"
                              :placeholder="(node.properties && node.properties.placeholder) || ''"></el-input>
                </el-form-item>
            </el-form>
            <el-button v-else-if="node.type === 'Button'" type="primary" icon="el-icon-check"
                       @click="invoke">{{(node.properties && node.properties.label) || '提交'}}</el-button>
            <el-table v-else-if="node.type === 'Table'" :data="rows" border stripe class="pivot-virtual-table">
                <el-table-column v-for="column in node.columns" :key="column.key"
                                 :prop="column.key" :label="column.label"
                                 :width="column.width || undefined"
                                 :sortable="column.sortable ? 'custom' : false"></el-table-column>
            </el-table>
            <ul v-else-if="node.type === 'List'" class="pivot-virtual-list">
                <li v-for="(item, index) in rows" :key="index">{{text(item)}}</li>
                <li v-if="!rows.length" class="pivot-virtual-empty">{{(node.properties && node.properties.emptyText) || '暂无数据'}}</li>
            </ul>
            <div v-else-if="node.type === 'Function' && output != null"
                 class="pivot-virtual-function"
                 :class="{'is-loaded': output !== undefined}">
                <pre>{{JSON.stringify(output, null, 2)}}</pre>
            </div>
        `
    });

    new Vue({
        el: root,
        data: {
            title: root.dataset.title || 'NeuCharPivot',
            published: false,
            loadError: '',
            pending: {},
            loading: false,
            nodes: [],
            dataMap: {},
            formValues: {}
        },
        created() {
            this.load();
        },
        methods: {
            async load() {
                if (this.loading || Object.keys(this.pending).length) return;
                this.loading = true;
                this.loadError = '';
                this.published = false;
                this.nodes = [];
                this.dataMap = {};
                this.formValues = {};
                try {
                    const response = await fetch(root.dataset.definitionUrl, {
                        credentials: 'same-origin'
                    });
                    const body = await readPageResponse(response, '页面加载失败');
                    if (body.published === false) return;
                    if (body.published !== true) throw new Error('页面加载失败');
                    const definition = JSON.parse(body.definitionJson);
                    this.title = definition.title || this.title;
                    this.nodes = definition.nodes || [];
                    this.published = true;
                    const functions = [];
                    this.collectFunctions(this.nodes, functions);
                    const actionIds = [];
                    this.collectActionIds(this.nodes, actionIds);
                    await Promise.all(functions
                        .filter(node =>
                            !actionIds.includes(node.id) &&
                            !Object.values(node.bindings || {}).some(binding =>
                                binding.source === 'PageParameter'))
                        .map(node => this.invoke(node)));
                } catch (error) {
                    this.loadError = error.message || '页面加载失败';
                } finally {
                    this.loading = false;
                }
            },
            collectFunctions(nodes, result) {
                (nodes || []).forEach(node => {
                    if (node.type === 'Function') result.push(node);
                    this.collectFunctions(node.children, result);
                });
            },
            collectActionIds(nodes, result) {
                (nodes || []).forEach(node => {
                    if (node.type === 'Button' && node.properties && node.properties.functionNodeId) {
                        result.push(node.properties.functionNodeId);
                    }
                    this.collectActionIds(node.children, result);
                });
            },
            async invoke(node) {
                let target = node;
                if (node.type === 'Button' && node.properties && node.properties.functionNodeId) {
                    target = this.findNode(this.nodes, node.properties.functionNodeId);
                }
                if (!target || target.type !== 'Function') {
                    this.$message.warning('按钮尚未绑定可执行 Function。');
                    return;
                }
                const parameters = {};
                Object.keys(target.bindings || {}).forEach(name => {
                    const binding = target.bindings[name];
                    if (binding.source === 'PageParameter') {
                        parameters[binding.value] = this.formValues[binding.value];
                    }
                });
                const token = root.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
                if (this.pending[target.id]) return;
                this.$set(this.pending, target.id, true);
                try {
                    const response = await fetch(root.dataset.executeUrl, {
                        method: 'POST',
                        credentials: 'same-origin',
                        headers: {
                            'Content-Type': 'application/json',
                            'RequestVerificationToken': token
                        },
                        body: JSON.stringify({ nodeId: target.id, parameters: parameters })
                    });
                    const body = await readPageResponse(response, 'Function 调用被拒绝');
                    if (body.success !== true) throw new Error('Function 调用被拒绝');
                    this.$set(this.dataMap, target.id, JSON.parse(body.json ?? body.Json));
                } catch (error) {
                    this.$set(this.dataMap, target.id, null);
                    this.$message.error(error.message || 'Function 调用被拒绝');
                } finally {
                    this.$delete(this.pending, target.id);
                }
            },
            findNode(nodes, id) {
                for (const node of (nodes || [])) {
                    if (node.id === id) return node;
                    const child = this.findNode(node.children, id);
                    if (child) return child;
                }
                return null;
            },
            openEditor() {
                window.location.href = root.dataset.editorUrl;
            }
        }
    });
})();
