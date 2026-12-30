// The page body is rendered inside the shared #app Vue root. Vue deliberately
// removes <script> tags while compiling that root, so resolve this template
// before mounting the root instead of using the deferred "#id" form.
window.ncfWorkflowText = window.ncfWorkflowText || function (source) {
    return typeof window.ncfST === 'function' ? window.ncfST(source) : source;
};
const MaxWorkflowConsoleEvents = 5000;
const MaxWorkflowLoopIterations = 100000;
const WorkflowFormulaDefinitions = [
    { name: 'if', label: 'Frontend.NeuCharWorkflow.ConditionAlternate', category: 'Frontend.NeuCharWorkflow.ConditionAdditional', arity: 3, description: 'Frontend.NeuCharWorkflow.ReturnsOneOfTwoValuesBasedOnAConditionTheFirstParameter' },
    { name: 'coalesce', label: 'Frontend.NeuCharWorkflow.FirstNonEmpty', category: 'Frontend.NeuCharWorkflow.ConditionAdditional', arity: 2, description: 'Frontend.NeuCharWorkflow.ReturnsTheFirstNonEmptyValueFromMultipleParametersMoreParametersCan' },
    { name: 'contains', label: 'Frontend.NeuCharWorkflow.Contains', category: 'Frontend.NeuCharWorkflow.ConditionAdditional', arity: 2, description: 'Frontend.NeuCharWorkflow.ChecksWhetherTextContainsASubstringOrAnArrayContainsTheSpecified' },
    { name: 'startsWith', label: 'Frontend.NeuCharWorkflow.PrefixMatch', category: 'Frontend.NeuCharWorkflow.ConditionAdditional', arity: 2, description: 'Frontend.NeuCharWorkflow.ChecksWhetherTextStartsWithTheSpecifiedContent' },
    { name: 'endsWith', label: 'Frontend.NeuCharWorkflow.SuffixMatch', category: 'Frontend.NeuCharWorkflow.ConditionAdditional', arity: 2, description: 'Frontend.NeuCharWorkflow.ChecksWhetherTextEndsWithTheSpecifiedContent' },
    { name: 'isEmpty', label: 'Frontend.NeuCharWorkflow.IsEmpty', category: 'Frontend.NeuCharWorkflow.ConditionAdditional', arity: 1, description: 'Frontend.NeuCharWorkflow.ChecksWhetherAValueIsNullEmptyTextOrAnEmptyArray' },
    { name: 'isNull', label: 'Frontend.NeuCharWorkflow.IsNull', category: 'Frontend.NeuCharWorkflow.ConditionAdditional', arity: 1, description: 'Frontend.NeuCharWorkflow.ChecksWhetherAValueIsNullEmptyTextAndEmptyArraysAre' },
    { name: 'substring', label: 'Frontend.NeuCharWorkflow.Substring', category: 'Frontend.NeuCharWorkflow.Text', arity: 3, description: 'Frontend.NeuCharWorkflow.ExtractsTextByStartPositionAndLengthLeaveLengthEmptyToExtract' },
    { name: 'trim', label: 'Frontend.NeuCharWorkflow.TrimWhitespace', category: 'Frontend.NeuCharWorkflow.Text', arity: 1, description: 'Frontend.NeuCharWorkflow.RemovesSpacesLineBreaksAndOtherWhitespaceFromBothEndsOfText' },
    { name: 'lower', label: 'Frontend.NeuCharWorkflow.Lowercase', category: 'Frontend.NeuCharWorkflow.Text', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsTextToLowercase' },
    { name: 'upper', label: 'Frontend.NeuCharWorkflow.Uppercase', category: 'Frontend.NeuCharWorkflow.Text', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsTextToUppercase' },
    { name: 'replace', label: 'Frontend.NeuCharWorkflow.ReplaceText', category: 'Frontend.NeuCharWorkflow.Text', arity: 3, description: 'Frontend.NeuCharWorkflow.ReplacesTheSpecifiedContentInTextWithNewContent' },
    { name: 'split', label: 'Frontend.NeuCharWorkflow.SplitText', category: 'Frontend.NeuCharWorkflow.Text', arity: 2, description: 'Frontend.NeuCharWorkflow.SplitsTextByADelimiterAndReturnsAnArray' },
    { name: 'concat', label: 'Frontend.NeuCharWorkflow.ConcatenateValues', category: 'Frontend.NeuCharWorkflow.TextArray', arity: 2, description: 'Frontend.NeuCharWorkflow.ConcatenatesTextWhenParametersContainArraysJoinsTheirItemsIntoANew' },
    { name: 'length', label: 'Frontend.NeuCharWorkflow.Length', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsTheTextLengthOrTheNumberOfArrayItems' },
    { name: 'count', label: 'Frontend.NeuCharWorkflow.Count', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.AnAliasForLengthReturnsTheTextLengthOrTheNumberOf' },
    { name: 'toArray', label: 'Frontend.NeuCharWorkflow.ToArray', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.WrapsASingleValueInAnArrayReturnsAnArrayCopyWhen' },
    { name: 'first', label: 'Frontend.NeuCharWorkflow.FirstItem', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsTheFirstItemOfAnArrayOrText' },
    { name: 'last', label: 'Frontend.NeuCharWorkflow.LastItem', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsTheLastItemOfAnArrayOrText' },
    { name: 'at', label: 'Frontend.NeuCharWorkflow.GetByIndex', category: 'Frontend.NeuCharWorkflow.Array', arity: 2, description: 'Frontend.NeuCharWorkflow.ReadsAnArrayOrTextItemByAZeroBasedIndex' },
    { name: 'join', label: 'Frontend.NeuCharWorkflow.JoinArray', category: 'Frontend.NeuCharWorkflow.Array', arity: 2, description: 'Frontend.NeuCharWorkflow.JoinsArrayItemsIntoTextUsingTheSpecifiedDelimiter' },
    { name: 'sort', label: 'Frontend.NeuCharWorkflow.Sort', category: 'Frontend.NeuCharWorkflow.Array', arity: 3, description: 'Frontend.NeuCharWorkflow.SortsAnArrayAnOptionalFieldPathAndAscDescDirectionCan' },
    { name: 'orderBy', label: 'Frontend.NeuCharWorkflow.SortByField', category: 'Frontend.NeuCharWorkflow.Array', arity: 3, description: 'Frontend.NeuCharWorkflow.ASemanticAliasForSortThatPerformsStableSortingByAnObject' },
    { name: 'reverse', label: 'Frontend.NeuCharWorkflow.Reverse', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsAReversedCopyOfTheArrayItems' },
    { name: 'take', label: 'Frontend.NeuCharWorkflow.TakeFirstItems', category: 'Frontend.NeuCharWorkflow.Array', arity: 2, description: 'Frontend.NeuCharWorkflow.ReturnsTheSpecifiedNumberOfItemsFromTheStartOfAnArray' },
    { name: 'skip', label: 'Frontend.NeuCharWorkflow.SkipFirstItems', category: 'Frontend.NeuCharWorkflow.Array', arity: 2, description: 'Frontend.NeuCharWorkflow.SkipsTheSpecifiedNumberOfItemsAtTheStartOfAnArray' },
    { name: 'flatten', label: 'Frontend.NeuCharWorkflow.FlattenOneLevel', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.FlattensOneLevelOfANestedArrayWithoutProcessingDeeperLevelsRecursively' },
    { name: 'sum', label: 'Frontend.NeuCharWorkflow.Sum', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsArrayItemsToNumbersAndSumsThem' },
    { name: 'min', label: 'Frontend.NeuCharWorkflow.Minimum', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsTheSmallestNumberAfterConvertingTheArrayItems' },
    { name: 'max', label: 'Frontend.NeuCharWorkflow.Maximum', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsTheLargestNumberAfterConvertingTheArrayItems' },
    { name: 'unique', label: 'Frontend.NeuCharWorkflow.Unique', category: 'Frontend.NeuCharWorkflow.Array', arity: 1, description: 'Frontend.NeuCharWorkflow.RemovesDuplicatesByTextRepresentationAndKeepsTheFirstOccurrence' },
    { name: 'keys', label: 'Frontend.NeuCharWorkflow.ObjectKeys', category: 'Frontend.NeuCharWorkflow.Object', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsAnArrayOfTheObjectPropertyNames' },
    { name: 'values', label: 'Frontend.NeuCharWorkflow.ObjectValues', category: 'Frontend.NeuCharWorkflow.Object', arity: 1, description: 'Frontend.NeuCharWorkflow.ReturnsAnArrayOfTheObjectPropertyValues' },
    { name: 'has', label: 'Frontend.NeuCharWorkflow.HasProperty', category: 'Frontend.NeuCharWorkflow.Object', arity: 2, description: 'Frontend.NeuCharWorkflow.ChecksWhetherAnObjectContainsTheSpecifiedPropertyName' },
    { name: 'toNumber', label: 'Frontend.NeuCharWorkflow.ToNumber', category: 'Frontend.NeuCharWorkflow.Type', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsAValueToANumber' },
    { name: 'toInt', label: 'Frontend.NeuCharWorkflow.ToInt32', category: 'Frontend.NeuCharWorkflow.Type', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsAValueToInt32' },
    { name: 'toLong', label: 'Frontend.NeuCharWorkflow.ToInt64', category: 'Frontend.NeuCharWorkflow.Type', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsAValueToInt64' },
    { name: 'toDecimal', label: 'Frontend.NeuCharWorkflow.ToDecimal', category: 'Frontend.NeuCharWorkflow.Type', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsAValueToDecimal' },
    { name: 'toBool', label: 'Frontend.NeuCharWorkflow.ToBoolean', category: 'Frontend.NeuCharWorkflow.Type', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsAValueToABooleanSupportingTrueFalseOrOneZero' },
    { name: 'toString', label: 'Frontend.NeuCharWorkflow.ToText', category: 'Frontend.NeuCharWorkflow.Type', arity: 1, description: 'Frontend.NeuCharWorkflow.ConvertsAValueToText' },
    { name: 'now', label: 'Frontend.NeuCharWorkflow.CurrentTime', category: 'Frontend.NeuCharWorkflow.Time', arity: 0, description: 'Frontend.NeuCharWorkflow.ReturnsTheCurrentUTCTimeAsISOText' },
    { name: 'formatDate', label: 'Frontend.NeuCharWorkflow.FormatDate', category: 'Frontend.NeuCharWorkflow.Time', arity: 2, description: 'Frontend.NeuCharWorkflow.FormatsADateUsingTheSpecifiedFormatTheDefaultFormatIsUsed' }
];
WorkflowFormulaDefinitions.forEach(definition => {
    definition.label = ncfWorkflowText(definition.label);
    definition.category = ncfWorkflowText(definition.category);
    definition.description = ncfWorkflowText(definition.description);
});
const workflowNodePickerTemplateElement = typeof document !== 'undefined'
    ? document.getElementById('workflow-node-picker-template')
    : null;
const workflowNodePickerTemplate = workflowNodePickerTemplateElement
    ? workflowNodePickerTemplateElement.innerHTML
    : '<div class="workflow-node-picker"></div>';

if (typeof Vue !== 'undefined' && typeof Vue.component === 'function') {
    Vue.component('workflow-node-picker', {
        template: workflowNodePickerTemplate,
        props: {
            functions: { type: Array, default: () => [] },
            objects: { type: Array, default: () => [] },
            pinnedFunctionKeys: { type: Array, default: () => [] },
            locked: { type: Boolean, default: false },
            edgeInsert: { type: Boolean, default: false }
        },
        data() {
            return {
                keyword: '',
                module: '',
                systemNodes: [
                    { type: 'condition', name: ncfWorkflowText('Frontend.NeuCharWorkflow.Condition'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.ConditionSupplemental'), icon: 'el-icon-s-operation' },
                    { type: 'delay', name: ncfWorkflowText('Frontend.NeuCharWorkflow.Waiting'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.Wait'), icon: 'el-icon-time' },
                    { type: 'loop', name: ncfWorkflowText('Frontend.NeuCharWorkflow.LoopFor'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.Loop'), icon: 'el-icon-refresh' },
                    { type: 'loop-end', name: ncfWorkflowText('Frontend.NeuCharWorkflow.LoopEnd'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.LoopEnd'), icon: 'el-icon-circle-check' },
                    { type: 'sub-workflow', name: ncfWorkflowText('Frontend.NeuCharWorkflow.CallWorkflow'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.CallWorkflowAlternate'), icon: 'el-icon-document' },
                    { type: 'code', name: ncfWorkflowText('Frontend.NeuCharWorkflow.SafeCode'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.SafeCode'), icon: 'el-icon-edit-outline' },
                    { type: 'aggregate', name: ncfWorkflowText('Frontend.NeuCharWorkflow.Aggregate'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.Aggregate'), icon: 'el-icon-collection' },
                    { type: 'merge', name: ncfWorkflowText('Frontend.NeuCharWorkflow.ItemByItemMerge'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.ItemByItemMerge'), icon: 'el-icon-sort' },
                    { type: 'parallel', name: ncfWorkflowText('Frontend.NeuCharWorkflow.Parallel'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.Parallel'), icon: 'el-icon-share' },
                    { type: 'console', name: ncfWorkflowText('Frontend.NeuCharWorkflow.ConsoleOutput'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.ConsoleOutputSupplemental'), icon: 'el-icon-monitor' },
                    { type: 'neubell', name: ncfWorkflowText('Frontend.NeuCharWorkflow.SendNeuBell'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.SendNeuBell'), icon: 'el-icon-bell' },
                    { type: 'human-input', name: ncfWorkflowText('Frontend.NeuCharWorkflow.HumanParticipant'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.HumanInput'), icon: 'el-icon-user-solid' },
                    { type: 'end', name: ncfWorkflowText('Frontend.NeuCharWorkflow.End'), label: ncfWorkflowText('Frontend.NeuCharWorkflow.EndAlternate'), icon: 'el-icon-circle-check' }
                ]
            };
        },
        computed: {
            moduleNames() {
                return [...new Set(this.functions.map(fn => fn.moduleName).filter(Boolean))].sort();
            },
            filteredSystemNodes() {
                return this.systemNodes.filter(node => this.matchesKeyword([
                    'system nodes',
                    node.type,
                    node.name,
                    node.label
                ]));
            },
            filteredFunctions() {
                return this.functions.filter(fn => {
                    const moduleMatched = !this.module || fn.moduleName === this.module;
                    const keywordMatched = this.matchesKeyword([
                        fn.functionName,
                        fn.moduleName,
                        fn.description,
                        fn.functionKey
                    ]);
                    return moduleMatched && keywordMatched;
                }).sort((left, right) => {
                    const pinDiff = Number(this.isPinned(right)) - Number(this.isPinned(left));
                    return pinDiff || String(left.moduleName).localeCompare(String(right.moduleName), 'zh-CN') ||
                        String(left.functionName).localeCompare(String(right.functionName), 'zh-CN');
                });
            },
            filteredObjects() {
                return this.objects.filter(object => this.matchesKeyword([
                    object.providerId,
                    object.objectId,
                    object.kind,
                    this.objectKindLabel(object),
                    object.name,
                    object.description,
                    ...Object.values(object.metadata || {})
                ]));
            }
        },
        methods: {
            matchesKeyword(values) {
                const keyword = this.keyword.trim().toLowerCase();
                return !keyword || values.some(value => String(value || '').toLowerCase().includes(keyword));
            },
            objectKindLabel(object) {
                return object?.kind === 'a2a' ? ncfWorkflowText('Frontend.NeuCharWorkflow.RemoteATwoAAgent') : object?.kind === 'agent-group' ? ncfWorkflowText('Frontend.NeuCharWorkflow.AgentGroup') : ncfWorkflowText('Frontend.NeuCharWorkflow.StandaloneAgent');
            },
            functionIdentity(fn) { return `${String(fn.moduleUid).toLowerCase()}|${String(fn.functionKey).toLowerCase()}`; },
            isPinned(fn) { return this.pinnedFunctionKeys.includes(this.functionIdentity(fn)); },
            nodePreviewKey(kind, payload) {
                if (kind === 'system') return `system:${String(payload?.type || '')}`;
                if (kind === 'function') return `function:${this.functionIdentity(payload || {})}`;
                return `object:${String(payload?.providerId || '').toLowerCase()}:${String(payload?.objectId || '')}`;
            },
            previewAnchor(event) {
                const target = event && (event.currentTarget || event.target);
                if (!target || typeof target.getBoundingClientRect !== 'function') return null;
                const rect = target.getBoundingClientRect();
                const left = Number(rect.left);
                const top = Number(rect.top);
                const right = Number(rect.right);
                const bottom = Number(rect.bottom);
                return {
                    left: Number.isFinite(left) ? left : 0,
                    top: Number.isFinite(top) ? top : 0,
                    right: Number.isFinite(right) ? right : left,
                    bottom: Number.isFinite(bottom) ? bottom : top,
                    width: Number.isFinite(Number(rect.width)) ? Number(rect.width) : Math.max(0, right - left),
                    height: Number.isFinite(Number(rect.height)) ? Number(rect.height) : Math.max(0, bottom - top)
                };
            },
            previewNode(kind, payload, mode, event) {
                if (!payload) return;
                this.$emit('preview-node', {
                    kind,
                    payload,
                    key: this.nodePreviewKey(kind, payload),
                    anchor: this.previewAnchor(event)
                }, mode === 'click' ? 'click' : 'hover');
            },
            hideNodePreview(kind, payload) {
                this.$emit('hide-preview-node', this.nodePreviewKey(kind, payload || {}));
            },
            previewSystem(node, mode, event) { this.previewNode('system', node, mode, event); },
            hideSystemPreview(node) { this.hideNodePreview('system', node); },
            selectSystem(node) {
                if (!this.locked && !(this.edgeInsert && node.type === 'end')) this.$emit('select-system', node.type, node.name);
            },
            selectFunction(fn) {
                if (!this.locked && fn && fn.moduleAvailable) this.$emit('select-function', fn);
            },
            selectObject(object) {
                if (!this.locked && object && object.enabled) this.$emit('select-object', object);
            },
            startDrag(event, kind, payload) {
                const unavailable = (kind === 'function' && !payload?.moduleAvailable) || (kind === 'object' && !payload?.enabled);
                if (this.locked || unavailable || (this.edgeInsert && kind === 'system' && payload && payload.type === 'end')) {
                    event.preventDefault();
                    return;
                }
                if (event.dataTransfer) {
                    event.dataTransfer.effectAllowed = 'copy';
                    event.dataTransfer.setData('text/plain', 'neucharworkflow-node');
                }
                this.$emit('hide-preview-node');
                this.$emit('drag-node', kind, payload);
            },
            startSystemDrag(event, node) { this.startDrag(event, 'system', node); },
            startFunctionDrag(event, fn) { this.startDrag(event, 'function', fn); },
            startObjectDrag(event, object) { this.startDrag(event, 'object', object); },
            finishDrag() { this.$emit('drag-end'); }
        }
    });

    Vue.component('workflow-rich-text-input', {
        props: {
            value: { type: [String, Number, Object], default: '' },
            disabled: { type: Boolean, default: false },
            multiline: { type: Boolean, default: false },
            rows: { type: Number, default: 4 },
            maxlength: { type: [Number, String], default: null },
            showWordLimit: { type: Boolean, default: false },
            placeholder: { type: String, default: '' },
            helpText: { type: String, default: '' },
            editable: { type: Boolean, default: true },
            editLabel: { type: String, default: ncfWorkflowText('Frontend.NeuCharWorkflow.VariableFormula') }
        },
        template: `
            <div :class="['workflow-rich-text-input', {'is-disabled': disabled, 'is-multiline': multiline}]">
                <div class="workflow-rich-text-input-header">
                    <span class="workflow-rich-text-badge"><i class="el-icon-magic-stick"></i>${ncfWorkflowText('Frontend.NeuCharWorkflow.SupportsFormulaText')}</span>
                    <el-tooltip v-if="helpText" effect="dark" placement="top-start" :content="helpText">
                        <i class="el-icon-info workflow-rich-text-info" tabindex="0" :aria-label="${ncfWorkflowText('Frontend.NeuCharWorkflow.FormulaTextDescription')}"></i>
                    </el-tooltip>
                </div>
                <div class="workflow-rich-text-input-control">
                    <el-input :value="value"
                              :type="multiline ? 'textarea' : 'text'"
                              :rows="rows"
                              :disabled="disabled"
                              :maxlength="maxlength"
                              :show-word-limit="showWordLimit"
                              :placeholder="placeholder"
                              @input="$emit('input', $event)"></el-input>
                    <el-button v-if="editable"
                               type="default"
                               icon="el-icon-connection"
                               :disabled="disabled"
                               :title="editLabel"
                               :aria-label="editLabel"
                               @mousedown.stop
                               @mouseup.stop
                               @click.stop="$emit('edit-template')">{{editLabel}}</el-button>
                </div>
            </div>`
    });
}

new Vue({
    el: '#app',
    data() {
        return {
            loading: false,
            workflows: [],
            functions: [],
            workflowObjects: [],
            workflowFileSelections: {},
            chatModels: [],
            observedOutputSchemas: [],
            keyword: '',
            workflowClock: Date.now(),
            workflowClockTimer: null,
            listCollapsed: false,
            paletteCollapsed: true,
            inspectorCollapsed: true,
            pinnedFunctions: [],
            editing: false,
            draftLoaded: false,
            discardConfirming: false,
            webhookHelpVisible: false,
            workflowSettingsVisible: false,
            templateEditorPlaceholder: ncfWorkflowText('Frontend.NeuCharWorkflow.ForExampleGenerateASummaryBasedOnValue'),
            templateEditorBindingHelp: ncfWorkflowText('Frontend.NeuCharWorkflow.RemovingAVariableTagAlsoRemovesItsCorrespondingPlaceholderFromTheText'),
            templateEditor: {
                visible: false,
                nodeId: '',
                configKey: '',
                parameterName: '',
                targetType: '',
                assignmentIndex: -1,
                fieldLabel: '',
                allowBindings: true,
                text: '',
                bindings: [],
                pendingSelection: [],
                selectionStart: 0,
                selectionEnd: 0
            },
            loopHighlight: {
                nodeIds: [],
                labelNodeIds: [],
                edgeIds: []
            },
            loopHighlightTimer: null,
            loopHighlightSequence: 0,
            selectedNodeId: '',
            selectedNodeIds: [],
            selectionBox: { active: false, startX: 0, startY: 0, endX: 0, endY: 0, additive: false },
            connectionDraft: { sourceId: '', sourceHandle: '', x: 0, y: 0 },
            canvasPan: { active: false, moved: false, startX: 0, startY: 0, startScrollLeft: 0, startScrollTop: 0 },
            suppressCanvasContextMenuUntil: 0,
            contextMenu: { visible: false, x: 0, y: 0, node: null },
            canvasContextMenu: { visible: false, x: 0, y: 0, point: null },
            edgeInsertMenu: { visible: false, edge: null, x: 0, y: 0 },
            canvasNodeInsertMenu: { visible: false, x: 0, y: 0, point: null },
            paletteDrag: { active: false, kind: '', payload: null, hoverEdgeId: '' },
            nodePreview: { visible: false, kind: '', payload: null, key: '', mode: 'hover', anchor: null },
            nodePreviewTimer: null,
            canvasSize: { width: 1200, height: 760 },
            canvasSafeInsets: { left: 0, right: 0 },
            canvasZoom: 1,
            canvasViewport: { width: 0, height: 0, scrollLeft: 0, scrollTop: 0, left: 0, right: 0, bottom: 0, windowWidth: 0, windowHeight: 0 },
            form: { id: 0, name: '', description: '', enabled: false, triggerType: 'manual', scheduleMode: 'interval', intervalSeconds: 300, dailyTime: '09:00', timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC', webhookMethod: 'any', webhookToken: '', webhookParameters: [], chatTitle: '', chatGreeting: '', chatAllowGuest: true, autoSaveMinutes: 3, revision: 0, runningCount: 0, graph: { nodes: [], edges: [], variables: [], layout: { direction: 'vertical' } } },
            saveState: {
                saving: false,
                lastSavedSignature: '',
                lastSavedLabel: '',
                lastDraftSignature: '',
                lastDraftLabel: '',
                status: 'idle',
                error: '',
                autoSaveBlockedSignature: '',
                timer: null
            },
            validation: { message: '', nodeIds: [], source: '' },
            run: {
                running: false,
                validating: false,
                aborting: false,
                input: '',
                runId: '',
                status: 'idle',
                events: [],
                lastSequence: 0,
                nodeStates: {},
                finalOutput: '',
                error: '',
                pollTimer: null,
                consoleOpen: false,
                humanInteractions: [],
                humanReplyVisible: false,
                humanReplyRequest: null,
                humanReplyInput: '',
                humanReplySubmitting: false
            }
        };
    },
    computed: {
        filteredWorkflows() {
            const keyword = this.keyword.trim().toLowerCase();
            return keyword ? this.workflows.filter(item => String(item.name).toLowerCase().includes(keyword)) : this.workflows;
        },
        graphNodeById() {
            return new Map((this.form.graph.nodes || []).map(node => [node.id, node]));
        },
        selectedNode() { return this.form.graph.nodes.find(node => node.id === this.selectedNodeId); },
        selectedNodes() {
            const selectedIds = new Set(this.selectedNodeIds || []);
            return this.form.graph.nodes.filter(node => selectedIds.has(node.id));
        },
        selectedDuplicableNodes() { return this.selectedNodes.filter(node => this.canDuplicateNode(node)); },
        selectedDeletableNodes() { return this.selectedNodes.filter(node => this.canDeleteNode(node)); },
        selectedFunction() {
            return this.selectedNode && this.selectedNode.type === 'function'
                ? this.findFunction(this.selectedNode.config)
                : null;
        },
        selectedFunctionParameters() {
            return this.selectedFunction ? this.functionParameters(this.selectedFunction) : [];
        },
        selectedNodeParameterOptions() {
            const node = this.selectedNode;
            if (!node?.config?.parameters) return new Map();

            const instanceParameter = this.selectedFunctionParameters.find(item =>
                String(item?.name || '').toLowerCase() === 'instanceid');
            if (!instanceParameter) return new Map();

            const instanceValue = node.config.parameters[instanceParameter.name];
            if (this.isBinding(instanceValue) || this.isTemplateValue(instanceValue)) return new Map();
            const instanceId = String(instanceValue || '').trim().toLowerCase();
            if (!instanceId) return new Map();

            const scopedOptions = new Map();
            this.selectedFunctionParameters.forEach(parameter => {
                const options = Array.isArray(parameter?.options) ? parameter.options : [];
                if (!options.some(option => this.connectorActionOptionInstanceId(option))) return;
                const matchingOptions = options.filter(option =>
                    this.connectorActionOptionInstanceId(option).toLowerCase() === instanceId);
                scopedOptions.set(String(parameter?.name || '').toLowerCase(), matchingOptions);
            });
            return scopedOptions;
        },
        selectedWorkflowObject() {
            if (!this.selectedNode || !['agent', 'agent-group', 'a2a'].includes(this.selectedNode.type)) return null;
            const config = this.selectedNode.config || {};
            return this.workflowObjects.find(item =>
                String(item.providerId || '').toLowerCase() === String(config.providerId || '').toLowerCase() &&
                String(item.objectId || '') === String(config.objectId || '')) || null;
        },
        disconnectedNodes() { return this.getDisconnectedNodes(); },
        connectionSourceName() {
            const node = this.form.graph.nodes.find(item => item.id === this.connectionDraft.sourceId);
            return node ? node.name : '';
        },
        editingLocked() { return this.run.running; },
        layoutDirection() {
            return this.form.graph && this.form.graph.layout && this.form.graph.layout.direction === 'horizontal'
                ? 'horizontal'
                : 'vertical';
        },
        activeInsertionEdgeId() { return this.paletteDrag.hoverEdgeId || ''; },
        subWorkflowTargets() {
            const currentId = Number(this.form.id || 0);
            return (this.workflows || []).filter(workflow => Number(workflow.id) !== currentId);
        },
        nodePreviewDetails() {
            return this.describeNodePreview(this.nodePreview);
        },
        nodePreviewStyle() {
            const anchor = this.nodePreview && this.nodePreview.anchor;
            if (!anchor) return { left: '50%', top: '50%', transform: 'translate(-50%, -50%)' };

            const root = typeof document !== 'undefined' ? document.documentElement : null;
            const viewportWidth = Number((typeof window !== 'undefined' && window.innerWidth) || (root && root.clientWidth) || 1280);
            const viewportHeight = Number((typeof window !== 'undefined' && window.innerHeight) || (root && root.clientHeight) || 800);
            const margin = 16;
            const gap = 12;
            const popupWidth = Math.min(420, Math.max(280, viewportWidth * 0.26));
            const popupHeight = Math.min(360, Math.max(220, viewportHeight * 0.36));
            const left = Number(anchor.left) || 0;
            const top = Number(anchor.top) || 0;
            const right = Number(anchor.right) || left;
            const bottom = Number(anchor.bottom) || top;
            const width = Number(anchor.width) || Math.max(0, right - left);
            const height = Number(anchor.height) || Math.max(0, bottom - top);
            const clamp = (value, minimum, maximum) => Math.max(minimum, Math.min(value, Math.max(minimum, maximum)));
            const clampLeft = value => clamp(value, margin, viewportWidth - popupWidth - margin);
            const clampTop = value => clamp(value, margin, viewportHeight - popupHeight - margin);
            const centeredTop = clampTop(top + (height - popupHeight) / 2);
            const centeredLeft = clampLeft(left + (width - popupWidth) / 2);
            const anchored = (x, y) => ({ left: `${x}px`, top: `${y}px`, transform: 'translate(0, 0)' });

            // Keep the source button outside the popup horizontally whenever possible.
            if (right + gap + popupWidth <= viewportWidth - margin) {
                return anchored(right + gap, centeredTop);
            }
            if (left - gap - popupWidth >= margin) {
                return anchored(left - gap - popupWidth, centeredTop);
            }

            // If neither side has enough room, use the vertical space around the button.
            const below = bottom + gap;
            if (below + popupHeight <= viewportHeight - margin) {
                return anchored(centeredLeft, below);
            }
            const above = top - gap - popupHeight;
            if (above >= margin) {
                return anchored(centeredLeft, above);
            }

            // Very small viewports may not have a complete side or vertical slot;
            // clamp the best side to the viewport while keeping the anchor visible as much as possible.
            const rightRoom = viewportWidth - right;
            const leftRoom = left;
            return anchored(clampLeft(rightRoom >= leftRoom ? right + gap : left - gap - popupWidth), centeredTop);
        },
        selectionBoxStyle() {
            const selection = this.selectionBox;
            const left = Math.min(Number(selection.startX || 0), Number(selection.endX || 0));
            const top = Math.min(Number(selection.startY || 0), Number(selection.endY || 0));
            return {
                left: `${left}px`,
                top: `${top}px`,
                width: `${Math.abs(Number(selection.endX || 0) - Number(selection.startX || 0))}px`,
                height: `${Math.abs(Number(selection.endY || 0) - Number(selection.startY || 0))}px`
            };
        },
        currentSaveSignature() {
            return JSON.stringify({
                name: String(this.form.name || '').trim(),
                description: String(this.form.description || '').trim(),
                enabled: !!this.form.enabled,
                triggerType: this.form.triggerType,
                scheduleMode: this.form.scheduleMode,
                intervalSeconds: Number(this.form.intervalSeconds || 300),
                dailyTime: String(this.form.dailyTime || '09:00'),
                timeZone: String(this.form.timeZone || 'UTC'),
                webhookMethod: this.form.webhookMethod,
                webhookToken: this.form.webhookToken,
                webhookParameters: this.form.webhookParameters,
                autoSaveMinutes: Number(this.form.autoSaveMinutes || 0),
                graph: this.form.graph
            });
        },
        saveDirty() {
            return this.editing && this.currentSaveSignature !== this.saveState.lastSavedSignature;
        },
        draftDirty() {
            return this.editing && this.currentSaveSignature !== this.saveState.lastDraftSignature;
        },
        saveStatusText() {
            if (this.saveState.saving) return ncfWorkflowText('Frontend.NeuCharWorkflow.Saving');
            if (this.saveState.status === 'error') return this.saveState.error || ncfWorkflowText('Frontend.NeuCharWorkflow.SaveFailed');
            if (this.saveState.status === 'awaiting-approval' && !this.draftDirty) {
                return ncfWorkflowText('Frontend.NeuCharWorkflow.ProposalAwaitingApproval');
            }
            if (this.saveState.status === 'draft-saved' && !this.draftDirty) {
                return ncfWorkflowText('Frontend.NeuCharWorkflow.DraftSavedValue').replace('{0}', this.saveState.lastDraftLabel);
            }
            if (this.saveDirty) return ncfWorkflowText('Frontend.NeuCharWorkflow.UnsavedChanges');
            if (this.disconnectedNodes.length) return ncfWorkflowText('Frontend.NeuCharWorkflow.DraftValueDisconnectedNodes').replace('{0}', this.disconnectedNodes.length);
            if (this.saveState.lastSavedLabel) return ncfWorkflowText('Frontend.NeuCharWorkflow.SavedValue').replace('{0}', this.saveState.lastSavedLabel);
            return this.form.id ? ncfWorkflowText('Frontend.NeuCharWorkflow.Saved') : ncfWorkflowText('Frontend.NeuCharWorkflow.NotSaved');
        },
        validationIssues() {
            const message = String(this.validation?.message || '').trim();
            if (!message) return [];
            const nodeIds = Array.isArray(this.validation?.nodeIds) ? this.validation.nodeIds : [];
            if (!nodeIds.length) return [{ nodeId: '', label: ncfWorkflowText('Frontend.NeuCharWorkflow.Workflow'), message }];
            return nodeIds.map(nodeId => {
                const node = this.form.graph.nodes.find(item => item.id === nodeId);
                return { nodeId, label: node ? (node.name || node.id) : nodeId, message };
            });
        },
        shellClasses() {
            return {
                'list-collapsed': this.listCollapsed,
                'palette-collapsed': this.paletteCollapsed,
                'inspector-collapsed': this.inspectorCollapsed,
                'is-running': this.run.running
            };
        },
        runStatusText() {
            if (this.run.validating) return window.ncfWorkflowText('Frontend.NeuCharWorkflow.ValidatingParametersAndNodeReferences');
            if (this.run.aborting) return window.ncfWorkflowText('Frontend.NeuCharWorkflow.AbortingWorkflowWaitingForTheCurrentNodeToCancel');
            if (this.run.running && this.run.humanInteractions.length) return window.ncfWorkflowText('Frontend.NeuCharWorkflow.WaitingForHumanInputOrApprovalWorkflowIsPaused');
            if (this.run.running) return window.ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowIsRunningEditingIsLocked');
            if (this.run.status === 'success') return window.ncfWorkflowText('Frontend.NeuCharWorkflow.TheLatestTestRunSucceeded');
            if (this.run.status === 'failed') return window.ncfWorkflowText('Frontend.NeuCharWorkflow.TheLatestTestRunFailed');
            return window.ncfWorkflowText('Frontend.NeuCharWorkflow.TestRunReady');
        },
        webhookUrl() {
            return this.form.id
                ? `${window.location.origin}/api/Senparc.Xncf.NeuCharWorkflow/neuchar-workflow/webhook/${this.form.id}`
                : '';
        },
        chatUrl() {
            return this.form.id
                ? `${window.location.origin}/api/Senparc.Xncf.NeuCharWorkflow/neuchar-workflow/chat/${this.form.id}/page`
                : '';
        },
        templateEditorTitle() {
            return this.templateEditor.fieldLabel
                ? `${ncfWorkflowText('Frontend.NeuCharWorkflow.Edit')}${this.templateEditor.fieldLabel}`
                : ncfWorkflowText('Frontend.NeuCharWorkflow.EditTextAndInsertVariables');
        },
        templateEditorBindingHelpText() {
            return this.templateEditor.allowBindings
                ? this.templateEditorBindingHelp
                : ncfWorkflowText('Frontend.NeuCharWorkflow.ThisFieldSupportsOnlyTheCurrentInputAndRestrictedFormulasArbitraryJavaScript');
        },
        templateExpressionHelp() {
            const names = WorkflowFormulaDefinitions.map(item => item.name).join('、');
            return ncfWorkflowText('Frontend.NeuCharWorkflow.ExpressionSyntaxValueSupportsValueComparisonsAndPredicatesForNonStringParameters').replace('{0}', names);
        },
        templateEditorFormulaGroups() {
            const groups = [];
            const byCategory = new Map();
            WorkflowFormulaDefinitions.forEach(formula => {
                if (!byCategory.has(formula.category)) {
                    const group = { category: formula.category, items: [] };
                    byCategory.set(formula.category, group);
                    groups.push(group);
                }
                byCategory.get(formula.category).items.push(formula);
            });
            return groups;
        },
        canvasZoomPercent() { return Math.round(this.canvasZoom * 100); },
        scaledCanvasSize() {
            return {
                width: Math.max(1, Math.round(this.canvasSize.width * this.canvasZoom)),
                height: Math.max(1, Math.round(this.canvasSize.height * this.canvasZoom))
            };
        },
        canvasSurfaceStyle() {
            const insets = this.canvasSafeInsets || {};
            const left = Math.max(0, Number(insets.left) || 0);
            const right = Math.max(0, Number(insets.right) || 0);
            return {
                width: `${this.scaledCanvasSize.width + left + right}px`,
                height: `${this.scaledCanvasSize.height}px`
            };
        },
        canvasStageStyle() {
            const insets = this.canvasSafeInsets || {};
            return {
                width: `${this.canvasSize.width}px`,
                height: `${this.canvasSize.height}px`,
                left: `${Math.max(0, Number(insets.left) || 0)}px`,
                transform: `scale(${this.canvasZoom})`
            };
        },
        showMinimap() {
            const viewport = this.canvasViewport;
            const scaled = this.scaledCanvasSize;
            return this.canvasZoom > 1 && !!viewport.width &&
                (scaled.width > viewport.width + 1 || scaled.height > viewport.height + 1);
        },
        minimapMetrics() {
            const worldWidth = Math.max(1, Number(this.canvasSize.width) || 1);
            const worldHeight = Math.max(1, Number(this.canvasSize.height) || 1);
            const scale = Math.min(180 / worldWidth, 124 / worldHeight);
            return { scale, width: worldWidth * scale, height: worldHeight * scale };
        },
        minimapViewportStyle() {
            const metrics = this.minimapMetrics;
            const viewport = this.canvasViewport;
            const canvas = this.$refs && this.$refs.canvas;
            const stageContentTop = this.stageContentTop ? this.stageContentTop(canvas) : 0;
            const insets = this.canvasSafeInsets || {};
            const leftInset = Math.max(0, Number(insets.left) || 0);
            const worldWidth = Math.max(1, Number(this.canvasSize.width) || 1);
            const worldLeft = Math.max(0, (Number(viewport.scrollLeft || 0) - leftInset) / this.canvasZoom);
            const worldRight = Math.min(worldWidth,
                (Number(viewport.scrollLeft || 0) + Number(viewport.width || 0) - leftInset) / this.canvasZoom);
            const worldTop = Math.max(0, Number(viewport.scrollTop || 0) / this.canvasZoom);
            const width = Math.max(0, worldRight - worldLeft) * metrics.scale;
            const height = Math.min(metrics.height, Math.max(0, Number(viewport.height || 0) - stageContentTop) / this.canvasZoom * metrics.scale);
            return {
                left: `${Math.max(0, Math.min(metrics.width - width, worldLeft * metrics.scale))}px`,
                top: `${Math.max(0, Math.min(metrics.height - height, worldTop * metrics.scale))}px`,
                width: `${Math.max(0, width)}px`,
                height: `${Math.max(0, height)}px`
            };
        },
        canvasZoomControlsStyle() {
            const viewport = this.canvasViewport;
            if (!viewport.width || !viewport.height) return { display: 'none' };
            return {
                left: `${Math.round(viewport.left + 14)}px`,
                bottom: `${Math.max(14, Math.round(viewport.windowHeight - viewport.bottom + 14))}px`
            };
        },
        minimapStyle() {
            const viewport = this.canvasViewport;
            if (!viewport.width || !viewport.height) return { display: 'none' };
            return {
                right: `${Math.max(14, Math.round(viewport.windowWidth - viewport.right + 14))}px`,
                bottom: `${Math.max(14, Math.round(viewport.windowHeight - viewport.bottom + 14))}px`
            };
        },
        edgeInsertMenuStyle() {
            return {
                left: `${this.edgeInsertMenu.x}px`,
                top: `${this.edgeInsertMenu.y}px`
            };
        },
        canvasNodeInsertMenuStyle() {
            return {
                left: `${this.canvasNodeInsertMenu.x}px`,
                top: `${this.canvasNodeInsertMenu.y}px`
            };
        }
    },
    watch: {
        'form.autoSaveMinutes'() { this.scheduleAutoSave(); },
        'form.name'() { this.updateWorkflowPageTitle(); },
        listCollapsed() { this.refreshCanvasViewport(); },
        paletteCollapsed() { this.refreshCanvasViewportAfterPaneTransition(); },
        inspectorCollapsed() { this.refreshCanvasViewportAfterPaneTransition(); }
    },
    async created() {
        this._dragState = null;
        this._dragPositionById = null;
        this._pendingPointerMove = null;
        this._pointerMoveFrame = null;
        this._pointerMoveFrameIsAnimation = false;
        this.loadPinnedFunctions();
        await this.loadAll();
        await this.openTaskRoute();
    },
    mounted() {
        const previewMode = new URLSearchParams(window.location.search || '').get('preview') === '1';
        document.body.classList.toggle('workflow-chat-preview', previewMode);
        window.addEventListener('mousemove', this.onPointerMove);
        window.addEventListener('mouseup', this.onPointerUp);
        window.addEventListener('keydown', this.onSaveShortcut);
        window.addEventListener('beforeunload', this.onBeforeUnload);
        window.addEventListener('resize', this.updateCanvasViewport);
        window.addEventListener('scroll', this.updateCanvasViewport, true);
        if (typeof document !== 'undefined') document.addEventListener('click', this.onDocumentClick, true);
        if (typeof window !== 'undefined' && typeof window.setInterval === 'function') {
            this.workflowClockTimer = window.setInterval(() => { this.workflowClock = Date.now(); }, 30000);
        }
        this.$nextTick(() => {
            this.updateCanvasViewport();
            if (typeof ResizeObserver !== 'undefined' && this.$refs.canvas) {
                this.canvasResizeObserver = new ResizeObserver(() => this.updateCanvasViewport());
                this.canvasResizeObserver.observe(this.$refs.canvas);
            }
        });
    },
    beforeDestroy() {
        document.body.classList.remove('workflow-chat-preview');
        window.removeEventListener('mousemove', this.onPointerMove);
        window.removeEventListener('mouseup', this.onPointerUp);
        window.removeEventListener('keydown', this.onSaveShortcut);
        window.removeEventListener('beforeunload', this.onBeforeUnload);
        window.removeEventListener('resize', this.updateCanvasViewport);
        window.removeEventListener('scroll', this.updateCanvasViewport, true);
        this.cancelPendingPointerMove();
        if (typeof document !== 'undefined') document.removeEventListener('click', this.onDocumentClick, true);
        if (this.canvasResizeObserver) this.canvasResizeObserver.disconnect();
        if (this.workflowClockTimer !== null && this.workflowClockTimer !== undefined && typeof window !== 'undefined') {
            window.clearInterval(this.workflowClockTimer);
        }
        this.dismissNodePreview();
        this.clearLoopHighlight();
        this.clearAutoSaveTimer();
        this.clearRunPoll();
    },
    methods: {
        dailyTimeFromTrigger(trigger) {
            const hour = Math.min(23, Math.max(0, Number(trigger && trigger.dailyHour)));
            const minute = Math.min(59, Math.max(0, Number(trigger && trigger.dailyMinute)));
            return `${String(Number.isFinite(hour) ? hour : 9).padStart(2, '0')}:${String(Number.isFinite(minute) ? minute : 0).padStart(2, '0')}`;
        },
        isIntervalWorkflow(item) {
            return String(item && item.triggerType || '').toLowerCase() === 'interval';
        },
        workflowTriggerLabel(item) {
            const triggerType = String(item && item.triggerType || '').toLowerCase();
            if (triggerType === 'interval') return ncfWorkflowText('Frontend.NeuCharWorkflow.ScheduledTrigger');
            if (triggerType === 'webhook') return ncfWorkflowText('Frontend.NeuCharWorkflow.WebhookTrigger');
            if (triggerType === 'chat') return ncfWorkflowText('Frontend.NeuCharWorkflow.ChatTrigger');
            return ncfWorkflowText('Frontend.NeuCharWorkflow.ManualRun');
        },
        workflowTriggerTagType(item) {
            const triggerType = String(item && item.triggerType || '').toLowerCase();
            return triggerType === 'interval' ? 'warning' : triggerType === 'webhook' ? 'primary' : triggerType === 'chat' ? 'success' : 'info';
        },
        workflowNextRunDate(item) {
            if (!item || !item.nextRunAt) return null;
            const parsed = new Date(item.nextRunAt);
            return Number.isNaN(parsed.getTime()) ? null : parsed;
        },
        workflowScheduleText(item) {
            // Reference the reactive clock so relative text updates even when the list is not reloaded.
            const now = Number(this.workflowClock || Date.now());
            if (!item || !item.enabled) return ncfWorkflowText('Frontend.NeuCharWorkflow.Pause');
            const nextRun = this.workflowNextRunDate(item);
            if (!nextRun) return ncfWorkflowText('Frontend.NeuCharWorkflow.Waiting');
            const seconds = Math.ceil((nextRun.getTime() - now) / 1000);
            if (seconds <= 0) return ncfWorkflowText('Frontend.NeuCharWorkflow.TestRunReady');
            if (seconds < 60) return ncfWorkflowText('Frontend.NeuCharWorkflow.RunsInLessThanOneMinute');
            const minutes = Math.ceil(seconds / 60);
            if (minutes < 60) return ncfWorkflowText('Frontend.NeuCharWorkflow.RunsInValueMinutes').replace('{0}', minutes);
            const hours = Math.ceil(minutes / 60);
            if (hours < 24) return ncfWorkflowText('Frontend.NeuCharWorkflow.RunsInValueHours').replace('{0}', hours);
            const days = Math.ceil(hours / 24);
            return ncfWorkflowText('Frontend.NeuCharWorkflow.RunsInValueDays').replace('{0}', days);
        },
        workflowScheduleTitle(item) {
            if (!this.isIntervalWorkflow(item)) return '';
            if (!item || !item.enabled) return ncfWorkflowText('Frontend.NeuCharWorkflow.Pause');
            const nextRun = this.workflowNextRunDate(item);
            if (!nextRun) return ncfWorkflowText('Frontend.NeuCharWorkflow.Waiting');
            const pad = value => String(value).padStart(2, '0');
            return ncfWorkflowText('Frontend.NeuCharWorkflow.NextRunValue').replace('{0}', `${nextRun.getFullYear()}-${pad(nextRun.getMonth() + 1)}-${pad(nextRun.getDate())} ${pad(nextRun.getHours())}:${pad(nextRun.getMinutes())}`);
        },
        emptyForm() {
            return { id: 0, name: '', description: '', enabled: false, triggerType: 'manual', scheduleMode: 'interval', intervalSeconds: 300, dailyTime: '09:00', timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC', webhookMethod: 'any', webhookToken: '', webhookParameters: [], chatTitle: '', chatGreeting: '', chatAllowGuest: true, autoSaveMinutes: 3, revision: 0, runningCount: 0, graph: { nodes: [], edges: [], variables: [], layout: { direction: 'vertical' } } };
        },
        ensureGraphLayout(graph) {
            const target = graph || { nodes: [], edges: [] };
            target.layout = target.layout && typeof target.layout === 'object' ? target.layout : {};
            target.layout.direction = target.layout.direction === 'horizontal' ? 'horizontal' : 'vertical';
            target.variables = Array.isArray(target.variables) ? target.variables.map(variable => ({
                name: String(variable?.name || ''),
                value: variable?.value == null ? '' : variable.value
            })) : [];
            return target;
        },
        systemNodePreview(type, fallbackName) {
            const definitions = {
                condition: {
                    title: ncfST('Frontend.NeuCharWorkflow.ConditionSupplemental'),
                    description: ncfST('Frontend.NeuCharWorkflow.UseTheLeftValueComparisonOperatorAndRightValueToChooseThe'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.LeftValueComparisonOperatorRightValueAndLoopControl') }, { label: ncfST('Frontend.NeuCharWorkflow.OutputBranches'), value: ncfST('Frontend.NeuCharWorkflow.TrueFalseBreak') }]
                },
                delay: {
                    title: ncfST('Frontend.NeuCharWorkflow.Wait'),
                    description: ncfST('Frontend.NeuCharWorkflow.WaitForTheSpecifiedNumberOfSecondsBeforeContinuingToDownstreamNodes'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.WaitDurationInSeconds') }]
                },
                loop: {
                    title: ncfST('Frontend.NeuCharWorkflow.LoopFor'),
                    description: ncfST('Frontend.NeuCharWorkflow.PassTheSameInputToTheLoopBodyTheSpecifiedNumberOf'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.RepeatCount'), value: ncfST('Frontend.NeuCharWorkflow.Fixed1100000IterationsOrAnUpstreamScalarValue') }, { label: ncfST('Frontend.NeuCharWorkflow.ExecutionMode'), value: ncfST('Frontend.NeuCharWorkflow.LoopLoopBodyLoopEndFollowingNode') }]
                },
                'loop-end': {
                    title: ncfST('Frontend.NeuCharWorkflow.LoopEnd'),
                    description: ncfST('Frontend.NeuCharWorkflow.MarksTheBoundaryOfTheCurrentForLoopContinueCompletesOneIteration'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.InputPort'), value: ncfST('Frontend.NeuCharWorkflow.ContinueBreak') }, { label: ncfST('Frontend.NeuCharWorkflow.Output'), value: ncfST('Frontend.NeuCharWorkflow.ContinueDownstreamAfterAllIterationsFinishOrAfterBreak') }]
                },
                'sub-workflow': {
                    title: ncfST('Frontend.NeuCharWorkflow.CallWorkflow'),
                    description: ncfST('Frontend.NeuCharWorkflow.PassTheCurrentInputToAnotherEnabledWorkflowAndReturnItsFinal'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.TargetWorkflowAndInput') }, { label: ncfST('Frontend.NeuCharWorkflow.Limit'), value: ncfST('Frontend.NeuCharWorkflow.OnlyYourOwnEnabledWorkflowsCanBeCalledNestingIsLimitedTo') }]
                },
                code: {
                    title: ncfST('Frontend.NeuCharWorkflow.SafeCode'),
                    description: ncfST('Frontend.NeuCharWorkflow.AssignValuesToDeclaredWorkflowVariablesInOrderOnlyRestrictedFormulasAreAlternate'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.VariableAssignmentsAndRestrictedFormulas') }, { label: ncfST('Frontend.NeuCharWorkflow.Output'), value: ncfST('Frontend.NeuCharWorkflow.PassTheOriginalInputToDownstreamNodes') }]
                },
                aggregate: {
                    title: ncfST('Frontend.NeuCharWorkflow.Aggregate'),
                    description: ncfST('Frontend.NeuCharWorkflow.WaitForAllActivatedUpstreamBranchesToFinishAggregateThemInConnection'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.MultipleUpstreamInputsAndOutputContent') }, { label: ncfST('Frontend.NeuCharWorkflow.Output'), value: ncfST('Frontend.NeuCharWorkflow.OneAggregatedResult') }]
                },
                merge: {
                    title: ncfST('Frontend.NeuCharWorkflow.ItemByItemMerge'),
                    description: ncfST('Frontend.NeuCharWorkflow.EachUpstreamInputIsSentDownstreamIndependentlyDownstreamNodesRunSeriallyIn'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.BindingsForMultipleUpstreamInputs') }, { label: ncfST('Frontend.NeuCharWorkflow.Output'), value: ncfST('Frontend.NeuCharWorkflow.EmitOneOutputForEachInput') }]
                },
                parallel: {
                    title: ncfST('Frontend.NeuCharWorkflow.Parallel'),
                    description: ncfST('Frontend.NeuCharWorkflow.SendTheSameInputToAnyNumberOfDownstreamNodesSoThe'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.ConnectAnyNumberOfBranchesFromTheOutput') }, { label: ncfST('Frontend.NeuCharWorkflow.Output'), value: ncfST('Frontend.NeuCharWorkflow.DistributeTheOriginalInputToEveryBranch') }]
                },
                console: {
                    title: ncfST('Frontend.NeuCharWorkflow.ConsoleOutputSupplemental'),
                    description: ncfST('Frontend.NeuCharWorkflow.RenderTheSpecifiedTemplateAndPrintItToTheExecutionConsoleAt'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.PrintedContentDefaultValue') }]
                },
                neubell: {
                    title: ncfST('Frontend.NeuCharWorkflow.SendNeuBell'),
                    description: ncfST('Frontend.NeuCharWorkflow.SendANeuBellReminderToSubscribersAndConfigureHowItIsConsumed'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.ConfigurableItems'), value: ncfST('Frontend.NeuCharWorkflow.SubscriptionTitleContentAndConsumptionMode') }, { label: ncfST('Frontend.NeuCharWorkflow.OptionalConsumption'), value: ncfST('Frontend.NeuCharWorkflow.CurrentReminderAllRemindersInTheSubscriptionViewOnly') }]
                },
                'human-input': {
                    title: ncfST('Frontend.NeuCharWorkflow.WaitForHumanInput'),
                    description: ncfST('Frontend.NeuCharWorkflow.CreateANeuBellReminderAndPauseTheCurrentBranchUntilAnAdministrator'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.Output'), value: ncfST('Frontend.NeuCharWorkflow.TextSubmittedByAPerson') }, { label: ncfST('Frontend.NeuCharWorkflow.ExternalRecovery'), value: ncfST('Frontend.NeuCharWorkflow.WhenEnabledAOneTimeRequestIDAndNodeRecoveryKeyCan') }]
                },
                end: {
                    title: ncfST('Frontend.NeuCharWorkflow.EndAlternate'),
                    description: ncfST('Frontend.NeuCharWorkflow.MarksTheEndOfTheWorkflowItCannotBeInsertedIntoAn'),
                    rows: [{ label: ncfST('Frontend.NeuCharWorkflow.Limit'), value: ncfST('Frontend.NeuCharWorkflow.NoFollowingNodeCannotBeInsertedIntoAnExistingEdge') }]
                }
            };
            return definitions[type] || { title: fallbackName || ncfST('Frontend.NeuCharWorkflow.SystemNodes'), description: ncfST('Frontend.NeuCharWorkflow.BuiltInWorkflowNode'), rows: [] };
        },
        describeNodePreview(preview) {
            const safePreview = preview || {};
            const payload = safePreview.payload || {};
            if (safePreview.kind === 'system') {
                const definition = this.systemNodePreview(payload.type, payload.name);
                return {
                    kind: ncfST('Frontend.NeuCharWorkflow.WorkflowSystemNodes'),
                    title: definition.title,
                    description: definition.description,
                    rows: definition.rows,
                    actionText: payload.type === 'end' ? ncfST('Frontend.NeuCharWorkflow.DragOntoTheCanvasToAddCannotBeInsertedIntoAnEdge') : ncfST('Frontend.NeuCharWorkflow.DoubleClickOrDragOntoTheCanvasToAdd')
                };
            }
            if (safePreview.kind === 'function') {
                const parameters = this.functionParameters(payload) || [];
                const rows = [
                    { label: ncfWorkflowText('Frontend.NeuCharWorkflow.Module'), value: String(payload.moduleName || ncfWorkflowText('Frontend.NeuCharWorkflow.UnlabeledModule')) },
                    { label: ncfWorkflowText('Frontend.NeuCharWorkflow.FunctionIdentifier'), value: String(payload.functionKey || ncfWorkflowText('Frontend.NeuCharWorkflow.Unlabeled')) },
                    { label: ncfWorkflowText('Frontend.NeuCharWorkflow.Status'), value: payload.moduleAvailable ? ncfWorkflowText('Frontend.NeuCharWorkflow.Available') : ncfWorkflowText('Frontend.NeuCharWorkflow.ModuleNotInstalledOrEnabled') }
                ];
                parameters.slice(0, 4).forEach((parameter, index) => {
                    const name = this.parameterDisplayName(parameter, index);
                    const description = this.parameterDescription(parameter);
                    rows.push({ label: `${ncfWorkflowText('Frontend.NeuCharWorkflow.Parameter')} · ${name}`, value: description || (parameter.required ? ncfWorkflowText('Frontend.NeuCharWorkflow.RequiredParameters') : ncfWorkflowText('Frontend.NeuCharWorkflow.OptionalParameters')) });
                });
                if (parameters.length > 4) rows.push({ label: ncfWorkflowText('Frontend.NeuCharWorkflow.MoreParameters'), value: `${parameters.length - 4} ${ncfWorkflowText('Frontend.NeuCharWorkflow.MoreParameters')}` });
                return {
                    kind: 'NeuCharPivot Function',
                    title: String(payload.functionName || ncfWorkflowText('Frontend.NeuCharWorkflow.UntitledFunction')),
                    description: String(payload.description || ncfWorkflowText('Frontend.NeuCharWorkflow.NoFunctionDescriptionIsAvailable')),
                    rows,
                    actionText: payload.moduleAvailable ? ncfWorkflowText('Frontend.NeuCharWorkflow.DoubleClickOrDragOntoTheCanvasToAdd') : ncfWorkflowText('Frontend.NeuCharWorkflow.TheModuleIsNotEnabledThisItemCannotBeAdded')
                };
            }
            if (safePreview.kind === 'object') {
                const metadata = payload.metadata || {};
                const objectType = this.objectKindLabel(payload);
                const description = String(metadata.description || payload.description || ncfWorkflowText('Frontend.NeuCharWorkflow.TheValueNodeProcessesUpstreamInputInTheWorkflow').replace('{0}', objectType));
                return {
                    kind: payload.kind === 'a2a' ? ncfWorkflowText('Frontend.NeuCharWorkflow.ATwoARemoteConnection') : 'AgentsManager',
                    title: String(payload.name || objectType),
                    description,
                    rows: [
                        { label: ncfWorkflowText('Frontend.NeuCharWorkflow.NodeType'), value: objectType },
                        { label: ncfWorkflowText('Frontend.NeuCharWorkflow.Module'), value: String(payload.moduleName || 'AgentsManager') },
                        { label: ncfWorkflowText('Frontend.NeuCharWorkflow.Status'), value: payload.enabled ? ncfWorkflowText('Frontend.NeuCharWorkflow.Available') : ncfWorkflowText('Frontend.NeuCharWorkflow.Unavailable') }
                    ],
                    actionText: payload.enabled ? ncfWorkflowText('Frontend.NeuCharWorkflow.DoubleClickOrDragOntoTheCanvasToAdd') : ncfWorkflowText('Frontend.NeuCharWorkflow.TheCurrentObjectIsUnavailableAndCannotBeAdded')
                };
            }
            return { kind: ncfWorkflowText('Frontend.NeuCharWorkflow.NodeDetails'), title: ncfWorkflowText('Frontend.NeuCharWorkflow.AddNodeAlternate'), description: '', rows: [], actionText: ncfWorkflowText('Frontend.NeuCharWorkflow.DoubleClickOrDragOntoTheCanvasToAdd') };
        },
        clearNodePreviewTimer() {
            if (this.nodePreviewTimer !== null && this.nodePreviewTimer !== undefined) window.clearTimeout(this.nodePreviewTimer);
            this.nodePreviewTimer = null;
        },
        showNodePreview(descriptor, mode) {
            if (!descriptor || !descriptor.kind || !descriptor.payload) return;
            const previewMode = mode === 'click' ? 'click' : 'hover';
            if (previewMode === 'hover' && this.nodePreview.visible && this.nodePreview.mode === 'click') return;
            this.clearNodePreviewTimer();
            this.nodePreview = {
                visible: true,
                kind: descriptor.kind,
                payload: descriptor.payload,
                key: descriptor.key || `${descriptor.kind}:${Date.now()}`,
                mode: previewMode,
                anchor: descriptor.anchor || null
            };
            if (previewMode === 'click') {
                this.nodePreviewTimer = window.setTimeout(() => this.dismissNodePreview(), 15000);
            }
        },
        dismissNodePreview() {
            this.clearNodePreviewTimer();
            this.nodePreview = { visible: false, kind: '', payload: null, key: '', mode: 'hover', anchor: null };
        },
        hideHoveredNodePreview(key) {
            if (this.nodePreview.visible && this.nodePreview.mode === 'hover' && (!key || key === this.nodePreview.key)) {
                this.dismissNodePreview();
            }
        },
        onDocumentClick(event) {
            if (!this.nodePreview.visible) return;
            const target = event && event.target;
            if (target && typeof target.closest === 'function' && target.closest('.workflow-node-picker, .workflow-node-preview')) return;
            this.dismissNodePreview();
        },
        async loadAll() {
            await this.refreshWorkflowList();
            // The catalog is independent of the workflow list. Let the page become
            // interactive while the optional designer metadata loads in the background.
            this.loadDesignerData();
            this.loadChatModels();
        },
        async refreshWorkflowList() {
            this.loading = true;
            try {
                const listResponse = await service.get('/Admin/NeuCharWorkflow/Index?handler=List');
                this.workflows = NeuCharWorkflowUi.unwrap(listResponse) || [];
            } catch (error) {
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowListRefreshFailed'), message: this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.PleaseTryAgainLater')), type: 'error' });
            } finally { this.loading = false; }
        },
        async loadDesignerData() {
            try {
                const response = await service.get('/Admin/NeuCharWorkflow/Index?handler=DesignerData');
                const data = NeuCharWorkflowUi.unwrap(response) || {};
                this.functions = data.functions || [];
                this.workflowObjects = data.objects || [];
            } catch (error) {
                this.functions = [];
                this.workflowObjects = [];
                this.$notify({
                    title: ncfWorkflowText('Frontend.NeuCharWorkflow.TheNodeCatalogIsTemporarilyUnavailable'),
                    message: this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.FailedToLoadTheFunctionAgentOrATwoANodeCatalog')),
                    type: 'warning'
                });
            }
        },
        async loadObservedOutputSchemas(workflowId) {
            const id = Number(workflowId || 0);
            if (!id) return;
            try {
                const response = await service.get(`/Admin/NeuCharWorkflow/Index?handler=ObservedOutputSchemas&id=${id}`);
                if (Number(this.form.id) !== id) return;
                this.observedOutputSchemas = NeuCharWorkflowUi.unwrap(response) || [];
            } catch (_) {
                // Observed fields are optional editor hints; a history read must not
                // delay or prevent opening the workflow.
            }
        },
        async loadChatModels() {
            try {
                const response = await service.post(
                    '/api/Senparc.Xncf.AIKernel/AIModelAppService/Xncf.AIKernel_AIModelAppService.GetListAsync',
                    {
                        page: 0,
                        size: 0,
                        order: 'Alias asc'
                    },
                    { customAlert: true });
                this.chatModels = (NeuCharWorkflowUi.unwrap(response) || [])
                    .filter(model => Number(model.configModelType) === 2);
            } catch (error) {
                this.chatModels = [];
                this.$notify({
                    title: ncfWorkflowText('Frontend.NeuCharWorkflow.TheModelListIsTemporarilyUnavailable'),
                    message: this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.CheckTheAIKernelModuleAndTheCurrentAccountSPermissions')),
                    type: 'warning'
                });
            }
        },
        async openTaskRoute() {
            const search = window.location && window.location.search;
            if (!search) return;
            const query = new URLSearchParams(search);
            const draftId = Number(query.get('draftId'));
            if (Number.isInteger(draftId) && draftId > 0) {
                try {
                    const response = await service.get(
                        `/Admin/NeuCharWorkflow/Index?handler=Draft&draftId=${encodeURIComponent(draftId)}`);
                    const draft = NeuCharWorkflowUi.unwrap(response);
                    if (!draft) throw new Error(ncfWorkflowText('Frontend.NeuCharWorkflow.TheTaskOrWorkflowNoLongerExists'));
                    this.applyImportedDraft(draft);
                } catch (error) {
                    this.$notify({
                        title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToOpenTask'),
                        message: this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.TheTaskOrWorkflowNoLongerExists')),
                        type: 'warning'
                    });
                }
                return;
            }
            const workflowId = Number(query.get('workflowId'));
            const runId = String(query.get('runId') || '').trim();
            if (!Number.isInteger(workflowId) || workflowId <= 0) return;

            try {
                await this.editWorkflow(workflowId, { runId });
                if (Number(this.form.id) !== workflowId || !runId) return;
                this.run.consoleOpen = true;
                this.run.runId = runId;
                this.run.running = true;
                this.run.status = 'running';
                this.run.lastSequence = 0;
                this.syncWorkflowRoute(this.form.id, this.run.runId);
                this.pollRun();
            } catch (error) {
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToOpenTask'), message: this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.TheTaskOrWorkflowNoLongerExists')), type: 'warning' });
            }
        },
        openSubWorkflow(workflowId) {
            const id = Number(workflowId || 0);
            if (!Number.isInteger(id) || id <= 0) return;
            const url = '/Admin/NeuCharWorkflow/Index?workflowId=' + encodeURIComponent(id);
            NeuCharWorkflowUi.openPage(url, ncfWorkflowText('Frontend.NeuCharWorkflow.Workflow'));
        },
        openWorkflowTasks(status) {
            const workflowId = Number(this.form && this.form.id || 0);
            if (!Number.isInteger(workflowId) || workflowId <= 0) return;
            const query = new URLSearchParams({ workflowId: String(workflowId) });
            if (status) query.set('status', status);
            NeuCharWorkflowUi.openPage(
                `/Admin/NeuCharWorkflow/Tasks?${query.toString()}`,
                ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowTaskList'));
        },
        openWorkflowAnalytics() {
            const workflowId = Number(this.form && this.form.id || 0);
            if (!Number.isInteger(workflowId) || workflowId <= 0) return;
            NeuCharWorkflowUi.openPage(
                `/Admin/NeuCharWorkflow/Analytics?workflowId=${encodeURIComponent(workflowId)}`,
                ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowAnalytics'));
        },
        exportWorkflow(format) {
            const workflowId = Number(this.form && this.form.id || 0);
            if (!Number.isInteger(workflowId) || workflowId <= 0) return;
            const selectedFormat = String(format || 'json').toLowerCase() === 'yaml' ? 'yaml' : 'json';
            window.location.assign(`/Admin/NeuCharWorkflow/Index?handler=Export&id=${encodeURIComponent(workflowId)}&format=${selectedFormat}`);
        },
        chooseWorkflowImport() {
            const input = this.$refs && this.$refs.workflowImportInput;
            if (input) input.click();
        },
        async importWorkflowFile(event) {
            const input = event && event.target;
            const file = input && input.files && input.files[0];
            if (!file) return;
            const extension = String(file.name || '').toLowerCase().endsWith('.yaml') ||
                String(file.name || '').toLowerCase().endsWith('.yml') ? 'yaml' : 'json';
            try {
                const content = await file.text();
                const previewResponse = await service.post('/Admin/NeuCharWorkflow/Index?handler=ValidateImport', {
                    content,
                    format: extension
                }, { customAlert: true });
                const preview = NeuCharWorkflowUi.unwrap(previewResponse);
                const errors = (preview && preview.errors) || [];
                if (errors.length || !preview || preview.valid !== true) {
                    const message = errors.map(error => error.message).join('；') || ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowFileValidationFailed');
                    this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToImport'), message, type: 'error', duration: 6000 });
                    return;
                }
                const secrets = (preview.secrets || []).length;
                const warning = secrets ? ` ${ncfWorkflowText('Frontend.NeuCharWorkflow.ValueSensitiveFieldsNeedToBeReconfiguredAfterImport').replace('{0}', secrets)}` : '';
                await this.$confirm(
                    ncfWorkflowText('Frontend.NeuCharWorkflow.ImportValueAsADisabledDraftValue').replace('{0}', preview.name || 'Imported Workflow').replace('{1}', warning),
                    ncfWorkflowText('Frontend.NeuCharWorkflow.ConfirmWorkflowImport'),
                    { confirmButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.ImportDraft'), cancelButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.Cancel'), type: 'warning' });
                const response = await service.post('/Admin/NeuCharWorkflow/Index?handler=Import', {
                    content,
                    format: extension
                }, { customAlert: true });
                const saved = NeuCharWorkflowUi.unwrap(response);
                this.applyImportedDraft(saved);
                await this.refreshWorkflowList();
                this.$notify({ title: 'Workflow', message: ncfWorkflowText('Frontend.NeuCharWorkflow.ImportedAsADisabledDraftCheckTheConfigurationBeforeEnablingIt'), type: 'success' });
            } catch (error) {
                if (!(error && error.message === 'cancel')) {
                    this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.ImportFailed'), message: this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowFileImportFailed')), type: 'error' });
                }
            } finally {
                if (input) input.value = '';
            }
        },
        hasAgentGroupConversation(event) {
            const reference = event && event.objectReference;
            return reference && reference.kind === 'agent-group' && Number(reference.chatTaskId) > 0;
        },
        openAgentGroupConversation(reference) {
            const chatTaskId = Number(reference && reference.chatTaskId || 0);
            const chatGroupId = Number(reference && reference.chatGroupId || 0);
            if (!Number.isInteger(chatTaskId) || chatTaskId <= 0) return;
            const query = new URLSearchParams({ tab: 'second', taskId: String(chatTaskId) });
            if (Number.isInteger(chatGroupId) && chatGroupId > 0) query.set('groupId', String(chatGroupId));
            NeuCharWorkflowUi.openPage(
                `/Admin/AgentsManager/Index#${query.toString()}`,
                ncfWorkflowText('Frontend.NeuCharWorkflow.ViewAgentGroupConversation'));
        },
        async createWorkflow() {
            if (this.editingLocked || this.saveState.saving || !await this.confirmDiscardChanges(ncfWorkflowText('Frontend.NeuCharWorkflow.NewWorkflow'))) return;
            this.form = this.emptyForm();
            this.draftLoaded = false;
            this.syncWorkflowRoute();
            this.updateWorkflowPageTitle();
            this.observedOutputSchemas = [];
            this.editing = true;
            this.workflowSettingsVisible = false;
            this.webhookHelpVisible = false;
            this.setSelectedNodes([], { openInspector: false });
            this.selectionBox = this.emptySelectionBox();
            this.resetSaveState();
            this.cancelConnection();
            this.closeEdgeInsertMenu();
            this.resetRunState();
            this.syncTriggerNode();
            this.$nextTick(this.autoLayout);
        },
        async editWorkflow(id, routeOptions) {
            if (this.editingLocked || this.saveState.saving || Number(id) === Number(this.form.id)) return;
            if (!await this.confirmDiscardChanges(ncfWorkflowText('Frontend.NeuCharWorkflow.Workflow'))) return;
            this.workflowSettingsVisible = false;
            this.webhookHelpVisible = false;
            this.loading = true;
            try {
                this.draftLoaded = false;
                const response = await service.get(`/Admin/NeuCharWorkflow/Index?handler=Detail&id=${id}`);
                const item = NeuCharWorkflowUi.unwrap(response);
                const graph = NeuCharWorkflowUi.parseJson(item.graphJson, { nodes: [], edges: [] });
                graph.nodes = graph.nodes || [];
                graph.edges = graph.edges || [];
                this.ensureGraphLayout(graph);
                graph.nodes.forEach(node => {
                    node.config = node.config || {};
                    node.x = Number.isFinite(Number(node.x)) ? Number(node.x) : 80;
                    node.y = Number.isFinite(Number(node.y)) ? Number(node.y) : 80;
                    if (node.type === 'function') node.config.parameters = node.config.parameters || {};
                    this.ensureWorkflowObjectPolicyConfig(node);
                });
                graph.edges.forEach(edge => {
                    const source = graph.nodes.find(node => node.id === edge.source);
                    const target = graph.nodes.find(node => node.id === edge.target);
                    edge.sourceHandle = source && source.type === 'condition'
                        ? (['false', 'break'].includes(edge.sourceHandle) ? edge.sourceHandle : 'true')
                        : 'default';
                    edge.targetHandle = target && target.type === 'loop-end'
                        ? (edge.targetHandle === 'break' ? 'break' : 'continue')
                        : 'default';
                });
                const trigger = NeuCharWorkflowUi.parseJson(item.triggerConfigJson, {});
                this.form = {
                    ...item,
                    graph,
                    scheduleMode: trigger.scheduleMode === 'daily' ? 'daily' : 'interval',
                    intervalSeconds: Number(trigger.intervalSeconds || 300),
                    dailyTime: this.dailyTimeFromTrigger(trigger),
                    timeZone: String(trigger.timeZone || this.form.timeZone || Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'),
                    webhookMethod: String(trigger.method || 'any').toLowerCase(),
                    webhookToken: String(trigger.token || ''),
                    webhookParameters: (trigger.parameters || []).map(parameter => ({
                        _id: this.makeId('webhook-parameter'),
                        name: parameter.name || '',
                        required: !!parameter.required,
                        description: parameter.description || ''
                    })),
                    chatTitle: String(trigger.title || ''),
                    chatGreeting: String(trigger.greeting || ''),
                    chatAllowGuest: trigger.allowGuest !== false,
                    autoSaveMinutes: Number(item.autoSaveMinutes ?? 3),
                    revision: Number(item.revision || 0)
                };
                window.NCF_ADMIN_FOOTER_AI_INITIAL_MESSAGE = `/edit-workflow --id=${Number(item.id || id)} --revision=${Number(item.revision || 0)} `;
                this.observedOutputSchemas = Array.isArray(item.observedOutputSchemas)
                    ? item.observedOutputSchemas
                    : [];
                this.editing = true;
                this.loadObservedOutputSchemas(item.id || id);
                this.setSelectedNodes(graph.nodes.length ? [graph.nodes[0]] : [], { openInspector: false });
                this.selectionBox = this.emptySelectionBox();
                this.cancelConnection();
                this.closeEdgeInsertMenu();
                this.resetRunState();
                this.markSaved();
                this.syncWorkflowRoute(item.id || id, routeOptions && routeOptions.runId);
                this.updateWorkflowPageTitle();
                this.$nextTick(() => {
                    if (graph.nodes.length > 1 && graph.nodes.every(node => Number(node.x) === 0)) {
                        this.autoLayout();
                    } else {
                        this.updateCanvasSize();
                    }
                    this.$nextTick(() => this.fitCanvasToNodes());
                });
            } finally { this.loading = false; }
        },
        makeId(prefix) { return `${prefix}-${Date.now()}-${Math.floor(Math.random() * 100000)}`; },
        syncTriggerNode() {
            if (this.editingLocked) return;
            const type = this.form.triggerType === 'interval'
                ? 'interval-trigger'
                : this.form.triggerType === 'webhook'
                    ? 'webhook-trigger'
                    : this.form.triggerType === 'chat' ? 'chat-trigger' : 'manual-trigger';
            const labels = { 'manual-trigger': ncfWorkflowText('Frontend.NeuCharWorkflow.ManualTrigger'), 'interval-trigger': ncfWorkflowText('Frontend.NeuCharWorkflow.ScheduledTrigger'), 'webhook-trigger': ncfWorkflowText('Frontend.NeuCharWorkflow.WebhookTrigger'), 'chat-trigger': ncfWorkflowText('Frontend.NeuCharWorkflow.ChatTrigger') };
            const existing = this.form.graph.nodes.find(node => String(node.type).endsWith('trigger'));
            if (existing) {
                existing.type = type;
                existing.name = labels[type] || ncfWorkflowText('Frontend.NeuCharWorkflow.ManualTrigger');
                existing.config = existing.config || {};
                if (type === 'webhook-trigger') {
                    existing.config.webhookParameters = (this.form.webhookParameters || []).map(parameter => ({ name: parameter.name, required: !!parameter.required, description: parameter.description || '' }));
                } else {
                    delete existing.config.webhookParameters;
                }
            } else {
                const trigger = { id: this.makeId('trigger'), type, name: labels[type] || ncfWorkflowText('Frontend.NeuCharWorkflow.ManualTrigger'), x: 430, y: 60, config: type === 'webhook-trigger' ? { webhookParameters: [] } : {} };
                this.form.graph.nodes.unshift(trigger);
                this.setSelectedNodes([trigger]);
            }
            this.updateCanvasSize();
        },
        createSimpleNode(type, name) {
            const config = type === 'condition'
                ? { left: '{{input}}', operator: 'equals', right: '', breakOn: '' }
                : type === 'delay' ? { seconds: 1 }
                    : type === 'loop' ? { count: 3 }
                    : type === 'loop-end' ? { loopId: '' }
                    : type === 'sub-workflow' ? { workflowId: 0, prompt: '{{input}}' }
                    : type === 'code' ? { assignments: [] }
                    : type === 'aggregate' ? { outputTemplate: '' }
                    : type === 'console' ? { printTemplate: '{{input}}' }
                    : type === 'neubell'
                        ? { title: ncfWorkflowText('Frontend.NeuCharWorkflow.ReminderTitle'), summary: '{{input}}', consumeMode: 'item' }
                        : type === 'human-input'
                            ? { title: ncfWorkflowText('Frontend.NeuCharWorkflow.ReminderTitle'), prompt: `${ncfWorkflowText('Frontend.NeuCharWorkflow.ForExamplePleaseAddApprovalComments')}: {{input}}`, externalResumeEnabled: false, externalResumeKey: '' }
                        : {};
            return { id: this.makeId(type), type, name, x: 80, y: 80, config };
        },
        generateHumanInputExternalKey(node) {
            if (this.editingLocked || !node || node.type !== 'human-input') return;
            const cryptoApi = window.crypto;
            if (!cryptoApi || typeof cryptoApi.getRandomValues !== 'function') {
                this.$message.error(ncfWorkflowText('Frontend.NeuCharWorkflow.ThisBrowserCannotSecurelyGenerateARecoveryKeyEnterAStrongRandom'));
                return;
            }
            const bytes = new Uint8Array(32);
            cryptoApi.getRandomValues(bytes);
            node.config.externalResumeKey = Array.from(bytes, byte => byte.toString(16).padStart(2, '0')).join('');
            this.$message.success(ncfWorkflowText('Frontend.NeuCharWorkflow.ANewExternalRecoveryKeyWasGeneratedGiveItToATrusted'));
        },
        createFunctionNode(fn) {
            return {
                id: this.makeId('function'),
                type: 'function',
                name: fn.functionName,
                x: 80,
                y: 80,
                config: {
                    functionId: Number(fn.id || 0),
                    moduleUid: fn.moduleUid,
                    functionKey: fn.functionKey,
                    parameters: NeuCharWorkflowUi.createParameterValues(fn)
                }
            };
        },
        createObjectNode(object) {
            const supportsHumanInTheLoop = String(object?.metadata?.supportsHumanInTheLoop || '').toLowerCase() === 'true';
            const supportsHumanParticipant = String(object?.metadata?.supportsHumanParticipant || '').toLowerCase() === 'true';
            return {
                id: this.makeId(object.kind),
                type: object.kind,
                name: object.name,
                x: 80,
                y: 80,
                config: {
                    providerId: object.providerId,
                    objectId: object.objectId,
                    prompt: '{{input}}',
                    aiModelId: null,
                    personality: true,
                    allowFunctionCalls: object.kind === 'agent' ? false : supportsHumanInTheLoop,
                    humanInTheLoopLevel: 0,
                    pluginToolPermission: 0,
                    mcpToolPermission: 0,
                    includeHumanParticipant: false,
                    chatMaxRound: 20
                }
            };
        },
        ensureWorkflowObjectPolicyConfig(node) {
            if (!node || !['agent', 'agent-group'].includes(node.type)) return;
            node.config = node.config || {};
            const defaults = {
                allowFunctionCalls: node.type === 'agent' ? false : true,
                aiModelId: 0,
                // Existing Workflow definitions used the task/default model for every Agent.
                // Keep those persisted graphs behaviorally stable; newly inserted nodes opt in.
                personality: false,
                humanInTheLoopLevel: 0,
                pluginToolPermission: 0,
                mcpToolPermission: 0,
                includeHumanParticipant: false,
                chatMaxRound: 20
            };
            Object.entries(defaults).forEach(([key, value]) => {
                if (node.config[key] === undefined || node.config[key] === null) {
                    this.$set(node.config, key, value);
                }
            });
        },
        addSimpleNode(type, name, insertionEdge) {
            if (this.editingLocked) return;
            this.dismissNodePreview();
            return this.appendNode(this.createSimpleNode(type, name), insertionEdge);
        },
        addFunctionNode(fn, insertionEdge) {
            if (this.editingLocked || !fn.moduleAvailable) return;
            this.dismissNodePreview();
            return this.appendNode(this.createFunctionNode(fn), insertionEdge);
        },
        addObjectNode(object, insertionEdge) {
            if (this.editingLocked || !object.enabled) return;
            this.dismissNodePreview();
            return this.appendNode(this.createObjectNode(object), insertionEdge);
        },
        insertSimpleNode(type, name) { return this.addSimpleNode(type, name, this.edgeInsertMenu.edge); },
        insertFunctionNode(fn) { return this.addFunctionNode(fn, this.edgeInsertMenu.edge); },
        insertObjectNode(object) { return this.addObjectNode(object, this.edgeInsertMenu.edge); },
        beginPaletteNodeDrag(kind, payload) {
            if (this.editingLocked || !kind || !payload) return;
            this.dismissNodePreview();
            this.closeContextMenu();
            this.closeCanvasContextMenu();
            this.closeCanvasNodeInsertMenu();
            this.closeEdgeInsertMenu();
            this.paletteDrag = { active: true, kind, payload, hoverEdgeId: '' };
        },
        endPaletteNodeDrag() {
            this.paletteDrag = { active: false, kind: '', payload: null, hoverEdgeId: '' };
        },
        onCanvasDragOver(event) {
            if (!this.paletteDrag.active || this.editingLocked) return;
            const edge = this.findEdgeAtPoint(this.canvasPoint(event));
            this.paletteDrag.hoverEdgeId = edge ? edge.id : '';
            if (event.dataTransfer) event.dataTransfer.dropEffect = 'copy';
        },
        onCanvasDrop(event) {
            if (!this.paletteDrag.active || this.editingLocked) return;
            const drag = this.paletteDrag;
            const point = this.canvasPoint(event);
            const edge = this.findEdgeAtPoint(point);
            this.endPaletteNodeDrag();
            if (edge) {
                if (drag.kind === 'system') this.addSimpleNode(drag.payload.type, drag.payload.name, edge);
                else if (drag.kind === 'function') this.addFunctionNode(drag.payload, edge);
                else if (drag.kind === 'object') this.addObjectNode(drag.payload, edge);
                return;
            }
            this.placePaletteNodeAtCanvas(drag.kind, drag.payload, point);
        },
        placePaletteNodeAtCanvas(kind, payload, point) {
            if (this.editingLocked || !payload) return null;
            let node = null;
            if (kind === 'system') node = this.createSimpleNode(payload.type, payload.name);
            else if (kind === 'function' && payload.moduleAvailable) node = this.createFunctionNode(payload);
            else if (kind === 'object' && payload.enabled) node = this.createObjectNode(payload);
            if (!node) return null;
            const snap = 20;
            node.x = Math.max(20, Math.round((Number(point?.x || 0) - 110) / snap) * snap);
            node.y = Math.max(50, Math.round((Number(point?.y || 0) - 46) / snap) * snap);
            this.form.graph.nodes.push(node);
            this.setSelectedNodes([node]);
            this.cancelConnection();
            this.closeEdgeInsertMenu();
            this.updateCanvasSize();
            this.scheduleAutoSave();
            return node;
        },
        appendNode(node, insertionEdge) {
            if (insertionEdge) return this.insertNodeIntoEdge(node, insertionEdge);
            const previous = [...this.form.graph.nodes].reverse().find(item =>
                item.type !== 'end' && item.type !== 'condition' && !this.form.graph.edges.some(edge => edge.source === item.id));
            this.form.graph.nodes.push(node);
            if (previous && !String(node.type).endsWith('trigger') && this.canConnect(previous, node, 'default')) {
                this.setTarget(previous, 'default', node.id, true);
            }
            this.setSelectedNodes([node]);
            this.autoLayout();
            return node;
        },
        insertNodeIntoEdge(node, edge, existingNode) {
            if (this.editingLocked || !node || node.type === 'end' || String(node.type || '').endsWith('trigger')) {
                if (!this.editingLocked) this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToInsertNode'), message: ncfWorkflowText('Frontend.NeuCharWorkflow.EndAndTriggerNodesCannotBeInsertedIntoAnExistingConnection'), type: 'warning' });
                return null;
            }
            const liveEdge = this.form.graph.edges.find(item => item.id === edge.id);
            const source = liveEdge && this.form.graph.nodes.find(item => item.id === liveEdge.source);
            const target = liveEdge && this.form.graph.nodes.find(item => item.id === liveEdge.target);
            if (!liveEdge || !source || !target) {
                this.closeEdgeInsertMenu();
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToInsertNode'), message: ncfWorkflowText('Frontend.NeuCharWorkflow.TheOriginalConnectionChangedReopenTheInsertMenu'), type: 'warning' });
                return null;
            }

            const sourceHandle = source.type === 'condition'
                ? (['false', 'break'].includes(liveEdge.sourceHandle) ? liveEdge.sourceHandle : 'true')
                : 'default';
            const insertedHandle = node.type === 'condition' ? 'true' : 'default';
            const originalTargetHandle = liveEdge.targetHandle || 'default';
            const originalEdges = this.form.graph.edges;
            this.form.graph.edges = originalEdges.filter(item => item.id !== liveEdge.id);
            const valid = this.canConnect(source, node, sourceHandle, this.targetHandleFor(source, node, sourceHandle)) &&
                this.canConnect(node, target, insertedHandle, originalTargetHandle);
            if (!valid) {
                this.form.graph.edges = originalEdges;
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToInsertNode'), message: ncfWorkflowText('Frontend.NeuCharWorkflow.TheTargetAlreadyHasAnUpstreamConnectionTheConnectionWouldCreateA'), type: 'warning' });
                return null;
            }

            const position = this.findInsertedNodePosition(source, target);
            node.x = position.x;
            node.y = position.y;
            if (!existingNode) this.form.graph.nodes.push(node);
            this.form.graph.edges.push(
                { id: this.makeId('edge'), source: source.id, target: node.id, sourceHandle, targetHandle: this.targetHandleFor(source, node, sourceHandle) },
                { id: this.makeId('edge'), source: node.id, target: target.id, sourceHandle: insertedHandle, targetHandle: originalTargetHandle });
            this.setSelectedNodes([node]);
            this.cancelConnection();
            this.closeEdgeInsertMenu();
            this.updateCanvasSize();
            this.scheduleAutoSave();
            return node;
        },
        insertExistingNodeIntoEdge(node, edge) {
            if (!node || !edge || this.editingLocked) return null;
            const relatedEdges = this.form.graph.edges.filter(item => item.source === node.id || item.target === node.id);
            if (relatedEdges.length) {
                this.$notify({
                    title: ncfWorkflowText('Frontend.NeuCharWorkflow.DisconnectTheNodeFirst'),
                    message: ncfWorkflowText('Frontend.NeuCharWorkflow.ToAvoidSilentlyChangingTheExistingFlowOnlyAnUnconnectedNodeCan'),
                    type: 'warning'
                });
                return null;
            }
            return this.insertNodeIntoEdge(node, edge, true);
        },
        findInsertedNodePosition(source, target) {
            const nodeWidth = 220;
            const nodeHeight = 92;
            const nodeGap = 20;
            const gridSize = 40;
            const sourceX = Number.isFinite(Number(source.x)) ? Number(source.x) : 20;
            const sourceY = Number.isFinite(Number(source.y)) ? Number(source.y) : 20;
            const targetX = Number.isFinite(Number(target.x)) ? Number(target.x) : sourceX + 280;
            const targetY = Number.isFinite(Number(target.y)) ? Number(target.y) : sourceY + 160;
            const preferred = {
                x: Math.max(20, Math.round(((sourceX + targetX) / 2) / gridSize) * gridSize),
                y: Math.max(20, Math.round(((sourceY + targetY) / 2) / gridSize) * gridSize)
            };
            const occupied = this.form.graph.nodes.map(item => ({ x: Number(item.x) || 0, y: Number(item.y) || 0 }));
            const isFree = candidate => !occupied.some(position =>
                Math.abs(candidate.x - position.x) < nodeWidth + nodeGap &&
                Math.abs(candidate.y - position.y) < nodeHeight + nodeGap);
            let best = null;
            let bestScore = Number.POSITIVE_INFINITY;
            for (let ring = 0; ring <= 12; ring++) {
                for (let offsetX = -ring; offsetX <= ring; offsetX++) {
                    for (let offsetY = -ring; offsetY <= ring; offsetY++) {
                        if (ring && Math.abs(offsetX) !== ring && Math.abs(offsetY) !== ring) continue;
                        const candidate = {
                            x: Math.max(20, preferred.x + offsetX * gridSize),
                            y: Math.max(20, preferred.y + offsetY * gridSize)
                        };
                        if (!isFree(candidate)) continue;
                        const distance = Math.hypot(candidate.x - preferred.x, candidate.y - preferred.y);
                        const directionalPenalty = this.isHorizontalLayout()
                            ? Math.abs(candidate.y - preferred.y) * .18
                            : Math.abs(candidate.x - preferred.x) * .18;
                        const score = distance + directionalPenalty;
                        if (score < bestScore) {
                            best = candidate;
                            bestScore = score;
                        }
                    }
                }
            }
            return best || preferred;
        },
        canDeleteNode(node) {
            return !!node && !String(node.type || '').endsWith('trigger');
        },
        canDuplicateNode(node) {
            return !!node && !String(node.type || '').endsWith('trigger');
        },
        isNodeBeingEdited(node) {
            return !!node &&
                this.editing &&
                !this.editingLocked &&
                !this.inspectorCollapsed &&
                this.selectedNodeId === node.id;
        },
        isNodeSelected(node) {
            return !!node && (this.selectedNodeIds || []).includes(node.id);
        },
        setSelectedNodes(nodes, options) {
            const selected = [...new Set((nodes || []).filter(Boolean).map(node => node.id))];
            const current = this.selectedNodeIds || [];
            const selectionChanged = selected.length !== current.length || selected.some((id, index) => id !== current[index]);
            const selectedNodeId = selected.length ? selected[selected.length - 1] : '';
            if (selectionChanged) this.selectedNodeIds = selected;
            if (this.selectedNodeId !== selectedNodeId) this.selectedNodeId = selectedNodeId;
            if (options?.openInspector !== false && selected.length && this.inspectorCollapsed) this.inspectorCollapsed = false;
        },
        duplicateNodes(nodes) {
            if (this.editingLocked) return [];
            const sourceNodes = (nodes || []).filter(node => this.canDuplicateNode(node));
            if (!sourceNodes.length) return [];
            const copiedIds = new Set(sourceNodes.map(node => node.id));
            const nodeIdMap = new Map();
            const copies = sourceNodes.map(node => {
                const copy = JSON.parse(JSON.stringify(node));
                copy.id = this.makeId(node.type || 'node');
                copy.name = ncfWorkflowText('Frontend.NeuCharWorkflow.CopyOfValue').replace('{0}', node.name || ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowNode'));
                copy.x = Number(node.x || 0) + 40;
                copy.y = Number(node.y || 0) + 40;
                nodeIdMap.set(node.id, copy.id);
                return copy;
            });
            const copiedEdges = this.form.graph.edges
                .filter(edge => copiedIds.has(edge.source) && copiedIds.has(edge.target))
                .map(edge => ({
                    ...JSON.parse(JSON.stringify(edge)),
                    id: this.makeId('edge'),
                    source: nodeIdMap.get(edge.source),
                    target: nodeIdMap.get(edge.target)
                }));
            this.form.graph.nodes.push(...copies);
            this.form.graph.edges.push(...copiedEdges);
            this.setSelectedNodes(copies);
            this.cancelConnection();
            this.closeEdgeInsertMenu();
            this.updateCanvasSize();
            this.scheduleAutoSave();
            return copies;
        },
        duplicateNode(node) {
            return this.duplicateNodes([node])[0] || false;
        },
        removeNodes(nodes) {
            if (this.editingLocked) return [];
            const removable = (nodes || []).filter(node => this.canDeleteNode(node));
            if (!removable.length) return [];
            const removedIds = new Set(removable.map(node => node.id));
            this.form.graph.nodes = this.form.graph.nodes.filter(node => !removedIds.has(node.id));
            this.form.graph.edges = this.form.graph.edges.filter(edge => !removedIds.has(edge.source) && !removedIds.has(edge.target));
            const remainingSelection = (this.selectedNodeIds || []).filter(id => !removedIds.has(id));
            const remainingNodes = this.form.graph.nodes.filter(node => remainingSelection.includes(node.id));
            this.setSelectedNodes(remainingNodes, { openInspector: false });
            this.cancelConnection();
            this.closeEdgeInsertMenu();
            this.updateCanvasSize();
            this.scheduleAutoSave();
            return removable;
        },
        removeNode(node) {
            this.removeNodes([node]);
        },
        openNodeContextMenu(event, node) {
            const documentElement = typeof document !== 'undefined' ? document.documentElement : null;
            const viewportWidth = Number(window.innerWidth || (documentElement && documentElement.clientWidth) || 0);
            const viewportHeight = Number(window.innerHeight || (documentElement && documentElement.clientHeight) || 0);
            const menuWidth = 156;
            if (!this.isNodeSelected(node)) this.setSelectedNodes([node]);
            const menuHeight = this.selectedNodeIds && this.selectedNodeIds.length > 1 ? 116 : 92;
            this.contextMenu = {
                visible: true,
                x: Math.max(0, viewportWidth ? Math.min(event.clientX, viewportWidth - menuWidth) : event.clientX),
                y: Math.max(0, viewportHeight ? Math.min(event.clientY, viewportHeight - menuHeight) : event.clientY),
                node
            };
            this.closeEdgeInsertMenu();
            this.closeCanvasContextMenu();
            this.closeCanvasNodeInsertMenu();
        },
        duplicateContextNode() {
            this.closeContextMenu();
            this.duplicateNodes(this.selectedDuplicableNodes);
        },
        removeContextNode() {
            this.closeContextMenu();
            this.removeNodes(this.selectedDeletableNodes);
        },
        closeContextMenu() {
            this.contextMenu.visible = false;
            this.contextMenu.node = null;
        },
        closeCanvasContextMenu() {
            this.canvasContextMenu = { visible: false, x: 0, y: 0, point: null };
        },
        closeCanvasNodeInsertMenu() {
            this.canvasNodeInsertMenu = { visible: false, x: 0, y: 0, point: null };
        },
        onCanvasContextMenu(event) {
            const target = event && event.target;
            if (Date.now() < Number(this.suppressCanvasContextMenuUntil || 0)) {
                this.suppressCanvasContextMenuUntil = 0;
                return;
            }
            if (this.canvasPan.active && this.canvasPan.moved) return;
            if (target && typeof target.closest === 'function' &&
                target.closest('.workflow-node, button, .workflow-edge-insert-menu, .workflow-context-menu, .canvas-zoom-controls, .canvas-minimap')) return;
            const tagName = String(target?.tagName || '').toLowerCase();
            if (['path', 'text', 'line'].includes(tagName)) return;
            this.openCanvasContextMenu(event);
        },
        openCanvasContextMenu(event) {
            const documentElement = typeof document !== 'undefined' ? document.documentElement : null;
            const viewportWidth = Number(window.innerWidth || (documentElement && documentElement.clientWidth) || 0);
            const viewportHeight = Number(window.innerHeight || (documentElement && documentElement.clientHeight) || 0);
            const menuWidth = 196;
            const menuHeight = 168;
            const point = this.canvasPoint(event);
            this.closeContextMenu();
            this.closeEdgeInsertMenu();
            this.closeCanvasNodeInsertMenu();
            this.cancelConnection();
            this.canvasContextMenu = {
                visible: true,
                x: Math.max(0, viewportWidth ? Math.min(event.clientX, viewportWidth - menuWidth) : event.clientX),
                y: Math.max(0, viewportHeight ? Math.min(event.clientY, viewportHeight - menuHeight) : event.clientY),
                point
            };
        },
        openCanvasNodeInsertMenu() {
            if (this.editingLocked || !this.canvasContextMenu.point) return;
            const point = this.canvasContextMenu.point;
            const menuWidth = 372;
            const menuHeight = 520;
            this.closeCanvasContextMenu();
            this.closeContextMenu();
            this.closeEdgeInsertMenu();
            this.canvasNodeInsertMenu = {
                visible: true,
                point,
                x: Math.max(18, Math.min(Math.max(18, this.canvasSize.width - menuWidth - 18), Math.round(point.x + 12))),
                y: Math.max(18, Math.min(Math.max(18, this.canvasSize.height - menuHeight - 18), Math.round(point.y + 12)))
            };
        },
        addCanvasContextNode(kind, payload) {
            const point = this.canvasNodeInsertMenu.point;
            this.closeCanvasNodeInsertMenu();
            this.dismissNodePreview();
            if (!point || !payload) return null;
            return this.placePaletteNodeAtCanvas(kind, payload, point);
        },
        addCanvasContextSimpleNode(type, name) {
            return this.addCanvasContextNode('system', { type, name });
        },
        addCanvasContextFunctionNode(fn) {
            return this.addCanvasContextNode('function', fn);
        },
        addCanvasContextObjectNode(object) {
            return this.addCanvasContextNode('object', object);
        },
        autoLayoutFromCanvasMenu() {
            this.closeCanvasContextMenu();
            this.autoLayout();
        },
        alignGridFromCanvasMenu() {
            this.closeCanvasContextMenu();
            this.alignToNearbyGrid();
        },
        fitCanvasFromCanvasMenu() {
            this.closeCanvasContextMenu();
            this.fitCanvasToNodes();
        },
        selectNode(node, event) {
            this.closeContextMenu();
            this.closeEdgeInsertMenu();
            this.closeCanvasContextMenu();
            this.closeCanvasNodeInsertMenu();
            if (!node) return;
            const current = this.selectedNodeIds || [];
            const additive = !!(event && (event.metaKey || event.ctrlKey));
            let next = current;
            if (additive) {
                next = current.includes(node.id)
                    ? current.filter(id => id !== node.id)
                    : [...current, node.id];
            } else if (!current.includes(node.id)) {
                next = [node.id];
            }
            const nodes = this.form.graph.nodes.filter(item => next.includes(item.id));
            this.setSelectedNodes(nodes);
            this.highlightLoopContext(node);
        },
        supportsMultipleInputs(node) { return node && ['aggregate', 'merge', 'function', 'loop-end'].includes(node.type); },
        supportsMultipleOutputs(node) { return node && ['condition', 'parallel'].includes(node.type); },
        targetFor(node, sourceHandle) {
            const edge = this.form.graph.edges.find(item => item.source === node.id && item.sourceHandle === sourceHandle);
            return edge ? edge.target : '';
        },
        incomingEdges(nodeId) { return this.form.graph.edges.filter(edge => edge.target === nodeId); },
        outgoingEdges(nodeId) { return this.form.graph.edges.filter(edge => edge.source === nodeId); },
        targetHandleFor(source, target, sourceHandle) {
            if (target?.type !== 'loop-end') return 'default';
            return source?.type === 'condition' && sourceHandle === 'break' ? 'break' : 'continue';
        },
        availableTargets(node, sourceHandle) {
            const handle = node.type === 'condition' ? sourceHandle : 'default';
            return this.form.graph.nodes.filter(target =>
                this.form.graph.edges.some(edge => edge.source === node.id && edge.target === target.id && edge.sourceHandle === handle) ||
                this.canConnect(node, target, handle, this.targetHandleFor(node, target, handle)));
        },
        canConnect(source, target, sourceHandle, targetHandle) {
            if (!source || !target || source.id === target.id || source.type === 'end' || String(target.type).endsWith('trigger')) return false;
            if (this.wouldCreateCycle(source.id, target.id)) return false;
            const handle = source.type === 'condition' ? sourceHandle : 'default';
            const targetHandleValue = targetHandle || this.targetHandleFor(source, target, handle);
            if (this.form.graph.edges.some(edge => edge.source === source.id && edge.target === target.id && edge.sourceHandle === handle && edge.targetHandle === targetHandleValue)) return false;
            const incoming = this.incomingEdges(target.id).filter(edge =>
                !(edge.source === source.id && edge.sourceHandle === handle && edge.targetHandle === targetHandleValue));
            if (incoming.length && !this.supportsMultipleInputs(target)) return false;
            if (target.type === 'loop-end' && incoming.some(edge => edge.targetHandle === targetHandleValue)) return false;
            if (source.type === 'condition' && handle === 'break' && target.type !== 'loop-end') return false;
            if (target.type === 'loop-end' && targetHandleValue === 'break' &&
                !(source.type === 'condition' && handle === 'break')) return false;
            return true;
        },
        wouldCreateCycle(sourceId, targetId) {
            const queue = [targetId];
            const visited = new Set();
            while (queue.length) {
                const current = queue.shift();
                if (current === sourceId) return true;
                if (visited.has(current)) continue;
                visited.add(current);
                this.form.graph.edges.filter(edge => edge.source === current).forEach(edge => queue.push(edge.target));
            }
            return false;
        },
        setTarget(node, sourceHandle, targetId, silent, targetHandle) {
            if (this.editingLocked) return false;
            const handle = node.type === 'condition' ? sourceHandle : 'default';
            const target = this.form.graph.nodes.find(item => item.id === targetId);
            const targetHandleValue = targetHandle || this.targetHandleFor(node, target, handle);
            if (targetId && this.form.graph.edges.some(edge =>
                edge.source === node.id && edge.target === targetId && edge.sourceHandle === handle && edge.targetHandle === targetHandleValue)) return true;
            if (targetId && !this.canConnect(node, target, handle, targetHandleValue)) {
                if (!silent) this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToConnect'), message: ncfWorkflowText('Frontend.NeuCharWorkflow.TheTargetAlreadyHasAnUpstreamConnectionTheConnectionWouldCreateA'), type: 'warning' });
                return false;
            }
            if (node.type !== 'parallel') {
                this.form.graph.edges = this.form.graph.edges.filter(edge =>
                    !(edge.source === node.id && edge.sourceHandle === handle));
            }
            if (targetId) {
                this.form.graph.edges.push({ id: this.makeId('edge'), source: node.id, target: targetId, sourceHandle: handle, targetHandle: targetHandleValue });
            }
            return true;
        },
        beginConnection(event, node, sourceHandle) {
            if (this.editingLocked || node.type === 'end') return;
            const point = this.canvasPoint(event);
            this._connectionDraftPosition = point;
            this.connectionDraft = {
                sourceId: node.id,
                sourceHandle: node.type === 'condition' ? sourceHandle : 'default',
                x: point.x,
                y: point.y
            };
            event.preventDefault();
        },
        completeConnection(node, targetHandle) {
            if (!this.connectionDraft.sourceId || this.editingLocked) return;
            const source = this.form.graph.nodes.find(item => item.id === this.connectionDraft.sourceId);
            this.setTarget(source, this.connectionDraft.sourceHandle, node.id, false, targetHandle);
            this.cancelConnection();
        },
        cancelConnection() {
            this._connectionDraftPosition = null;
            this.connectionDraft = { sourceId: '', sourceHandle: '', x: 0, y: 0 };
        },
        removeEdge(edge) {
            if (this.editingLocked) return;
            this.form.graph.edges = this.form.graph.edges.filter(item => item.id !== edge.id);
            if (this.edgeInsertMenu.edge && this.edgeInsertMenu.edge.id === edge.id) this.closeEdgeInsertMenu();
            this.scheduleAutoSave();
        },
        openEdgeInsertMenu(edge) {
            if (this.editingLocked || !edge) return;
            const liveEdge = this.form.graph.edges.find(item => item.id === edge.id);
            if (!liveEdge) return;
            const start = this.edgeStart(liveEdge);
            const end = this.edgeEnd(liveEdge);
            const menuWidth = 372;
            const menuHeight = 520;
            const x = (start.x + end.x) / 2 - menuWidth / 2;
            const y = (start.y + end.y) / 2 + 20;
            this.closeContextMenu();
            this.closeCanvasContextMenu();
            this.closeCanvasNodeInsertMenu();
            this.cancelConnection();
            this.edgeInsertMenu = {
                visible: true,
                edge: liveEdge,
                x: Math.max(18, Math.min(Math.max(18, this.canvasSize.width - menuWidth - 18), Math.round(x))),
                y: Math.max(18, Math.min(Math.max(18, this.canvasSize.height - menuHeight - 18), Math.round(y)))
            };
        },
        closeEdgeInsertMenu() {
            this.edgeInsertMenu = { visible: false, edge: null, x: 0, y: 0 };
        },
        closeCanvasOverlays() {
            this.cancelConnection();
            this.closeContextMenu();
            this.closeCanvasContextMenu();
            this.closeEdgeInsertMenu();
            this.closeCanvasNodeInsertMenu();
        },
        emptySelectionBox() {
            return { active: false, startX: 0, startY: 0, endX: 0, endY: 0, additive: false };
        },
        clearSelectionBox() {
            if (!this.selectionBox || !this.selectionBox.active) return false;
            this.selectionBox = this.emptySelectionBox();
            return true;
        },
        clearCanvasPointerInteraction() {
            this.clearSelectionBox();
            this.clearNodeDrag();
            if (this.canvasPan) {
                this.canvasPan.active = false;
                this.canvasPan.moved = false;
            }
        },
        onCanvasMouseDown(event) {
            if (event.button === 2) {
                this.startCanvasPan(event);
                return;
            }
            if (event.button !== 0) return;
            const target = event.target;
            if (target && typeof target.closest === 'function' &&
                target.closest('.workflow-node, button, .workflow-edge-insert-menu, .workflow-context-menu, .canvas-zoom-controls, .canvas-minimap')) return;
            this.startSelectionBox(event);
        },
        startSelectionBox(event) {
            if (event.button !== 0 || !this.$refs.canvas) return;
            const point = this.canvasPoint(event);
            this.closeCanvasOverlays();
            this.clearNodeDrag();
            this.selectionBox = {
                active: true,
                startX: point.x,
                startY: point.y,
                endX: point.x,
                endY: point.y,
                additive: !!(event.metaKey || event.ctrlKey)
            };
            event.preventDefault();
        },
        nodeIntersectsSelection(node, selection) {
            const left = Math.min(selection.startX, selection.endX);
            const right = Math.max(selection.startX, selection.endX);
            const top = Math.min(selection.startY, selection.endY);
            const bottom = Math.max(selection.startY, selection.endY);
            const nodeLeft = Number(node.x || 0);
            const nodeTop = Number(node.y || 0);
            const nodeRight = nodeLeft + 220;
            const nodeBottom = nodeTop + 92;
            return nodeLeft < right && nodeRight > left && nodeTop < bottom && nodeBottom > top;
        },
        completeSelectionBox() {
            const selection = { ...(this.selectionBox || this.emptySelectionBox()) };
            this.clearSelectionBox();
            if (!selection.active) return;
            const intersected = this.form.graph.nodes.filter(node => this.nodeIntersectsSelection(node, selection));
            const existing = selection.additive
                ? this.form.graph.nodes.filter(node => (this.selectedNodeIds || []).includes(node.id))
                : [];
            const selected = [...existing, ...intersected.filter(node => !existing.some(item => item.id === node.id))];
            this.setSelectedNodes(selected, { openInspector: selected.length === 1 });
        },
        refreshCanvasViewport() {
            if (typeof this.$nextTick === 'function') this.$nextTick(() => this.updateCanvasViewport());
            else this.updateCanvasViewport();
        },
        refreshCanvasViewportAfterPaneTransition() {
            this.refreshCanvasViewport();
            if (typeof window !== 'undefined') {
                window.setTimeout(() => this.refreshCanvasViewport(), 240);
            }
        },
        updateCanvasViewport() {
            const canvas = this.$refs && this.$refs.canvas;
            if (!canvas) return;
            const rect = canvas.getBoundingClientRect();
            const palette = this.$refs && this.$refs.palette;
            const inspector = this.$refs && this.$refs.inspector;
            const paletteRect = palette && typeof palette.getBoundingClientRect === 'function'
                ? palette.getBoundingClientRect()
                : null;
            const inspectorRect = inspector && typeof inspector.getBoundingClientRect === 'function'
                ? inspector.getBoundingClientRect()
                : null;
            const canvasWidth = Math.max(0, Number(canvas.clientWidth || rect.width || 0));
            const overlayGap = 18;
            const leftOverlayWidth = paletteRect && Number(paletteRect.left || 0) <= Number(rect.left || 0) + 1
                ? Math.max(0, Math.min(canvasWidth, Number(paletteRect.right || 0) - Number(rect.left || 0)))
                : 0;
            const rightOverlayWidth = inspectorRect && Number(inspectorRect.right || 0) >= Number(rect.right || 0) - 1
                ? Math.max(0, Math.min(canvasWidth, Number(rect.right || 0) - Number(inspectorRect.left || 0)))
                : 0;
            const nextSafeInsets = {
                left: leftOverlayWidth ? leftOverlayWidth + overlayGap : 0,
                right: rightOverlayWidth ? rightOverlayWidth + overlayGap : 0
            };
            const nextViewport = {
                width: Number(canvas.clientWidth || 0),
                height: Number(canvas.clientHeight || 0),
                scrollLeft: Number(canvas.scrollLeft || 0),
                scrollTop: Number(canvas.scrollTop || 0),
                left: Number(rect.left || 0),
                right: Number(rect.right || 0),
                bottom: Number(rect.bottom || 0),
                windowWidth: typeof window === 'undefined' ? 0 : Number(window.innerWidth || 0),
                windowHeight: typeof window === 'undefined' ? 0 : Number(window.innerHeight || 0)
            };
            const hasChanged = (current, next) => Object.keys(next).some(key => !current || current[key] !== next[key]);
            if (hasChanged(this.canvasSafeInsets, nextSafeInsets)) this.canvasSafeInsets = nextSafeInsets;
            if (hasChanged(this.canvasViewport, nextViewport)) this.canvasViewport = nextViewport;
        },
        clampCanvasZoom(value) {
            return Math.round(Math.min(2, Math.max(.02, Number(value) || 1)) * 100) / 100;
        },
        stageContentTop(canvas, canvasRect) {
            const stage = this.$refs && this.$refs.stage;
            if (!canvas || !stage || typeof stage.getBoundingClientRect !== 'function') return 0;
            const stageRect = stage.getBoundingClientRect();
            const rect = canvasRect || canvas.getBoundingClientRect();
            return Math.max(0, Number(stageRect.top || 0) - Number(rect.top || 0) + Number(canvas.scrollTop || 0));
        },
        setCanvasZoom(value, clientX, clientY) {
            const nextZoom = this.clampCanvasZoom(value);
            const currentZoom = this.canvasZoom || 1;
            const canvas = this.$refs && this.$refs.canvas;
            if (!canvas || nextZoom === currentZoom) {
                this.canvasZoom = nextZoom;
                return;
            }

            const rect = canvas.getBoundingClientRect();
            const stageContentTop = this.stageContentTop(canvas, rect);
            const insets = this.canvasSafeInsets || {};
            const safeLeft = Math.max(0, Number(insets.left) || 0);
            const safeRight = Math.max(0, Number(insets.right) || 0);
            const usableViewportWidth = Math.max(1, Number(canvas.clientWidth || 0) - safeLeft - safeRight);
            const localX = Number.isFinite(clientX)
                ? Math.max(0, Math.min(canvas.clientWidth, clientX - rect.left))
                : safeLeft + usableViewportWidth / 2;
            const localY = Number.isFinite(clientY)
                ? Math.max(0, Math.min(canvas.clientHeight, clientY - rect.top))
                : (canvas.clientHeight + Math.min(canvas.clientHeight, stageContentTop)) / 2;
            const worldX = (canvas.scrollLeft + localX - safeLeft) / currentZoom;
            const worldY = (canvas.scrollTop - stageContentTop + localY) / currentZoom;
            const nextScrollLeft = Math.max(0, safeLeft + worldX * nextZoom - localX);
            const nextScrollTop = Math.max(0, stageContentTop + worldY * nextZoom - localY);
            this.canvasZoom = nextZoom;

            const applyScrollPosition = () => {
                canvas.scrollLeft = nextScrollLeft;
                canvas.scrollTop = nextScrollTop;
                this.updateCanvasViewport();
            };
            if (typeof this.$nextTick === 'function') this.$nextTick(applyScrollPosition);
            else applyScrollPosition();
        },
        changeCanvasZoom(delta) { this.setCanvasZoom((this.canvasZoom || 1) + delta); },
        resetCanvasZoom() { this.setCanvasZoom(1); },
        onCanvasZoomInput(event) { this.setCanvasZoom(event?.target?.value); },
        zoomCanvas(event) {
            if (!event || !Number.isFinite(event.deltaY) || event.deltaY === 0) return;
            this.setCanvasZoom((this.canvasZoom || 1) + (event.deltaY < 0 ? .1 : -.1), event.clientX, event.clientY);
        },
        canvasPoint(event) {
            const canvas = this.$refs.canvas;
            if (!canvas) return { x: 0, y: 0 };
            const stage = this.$refs.stage;
            const rect = stage ? stage.getBoundingClientRect() : canvas.getBoundingClientRect();
            return {
                x: (event.clientX - rect.left) / this.canvasZoom,
                y: (event.clientY - rect.top) / this.canvasZoom
            };
        },
        startCanvasPan(event) {
            if (event.button !== 2) return;
            const canvas = this.$refs.canvas;
            if (!canvas) return;
            this.closeContextMenu();
            this.closeCanvasContextMenu();
            this.closeCanvasNodeInsertMenu();
            this.closeEdgeInsertMenu();
            this.clearNodeDrag();
            this.selectionBox = this.emptySelectionBox();
            this.cancelConnection();
            this.canvasPan = {
                active: true,
                moved: false,
                startX: event.clientX,
                startY: event.clientY,
                startScrollLeft: canvas.scrollLeft,
                startScrollTop: canvas.scrollTop
            };
            event.preventDefault();
        },
        startDrag(event, node) {
            if (this.editingLocked || event.button !== 0 || event.target.closest('button,.node-port')) return;
            const canvas = this.$refs.canvas;
            if (!canvas) return;
            this.selectionBox = this.emptySelectionBox();
            this.selectNode(node, event);
            if (event.metaKey || event.ctrlKey) return;
            const point = this.canvasPoint(event);
            const nodes = this.form.graph.nodes.filter(item => (this.selectedNodeIds || []).includes(item.id));
            const positions = nodes.map(item => ({ id: item.id, x: Number(item.x || 0), y: Number(item.y || 0) }));
            const positionById = new Map(positions.map(position => [position.id, { x: position.x, y: position.y }]));
            const nodeIds = new Set(positionById.keys());
            const stage = this.$refs.stage;
            const indexElements = (selector, attribute) => new Map(
                stage && typeof stage.querySelectorAll === 'function'
                    ? Array.from(stage.querySelectorAll(selector), element => [element.getAttribute(attribute), element])
                    : []);
            this._dragPositionById = positionById;
            this._dragState = {
                node,
                nodes,
                positions,
                positionById,
                affectedEdges: (this.form.graph.edges || []).filter(edge => nodeIds.has(edge.source) || nodeIds.has(edge.target)),
                nodeElementsById: indexElements('.workflow-node[data-node-id]', 'data-node-id'),
                edgeGroupsById: indexElements('.workflow-wires g[data-edge-id]', 'data-edge-id'),
                deleteButtonsByEdgeId: indexElements('.edge-delete[data-edge-id]', 'data-edge-id'),
                insertButtonsByEdgeId: indexElements('.edge-insert[data-edge-id]', 'data-edge-id'),
                startX: point.x,
                startY: point.y,
                offsetX: point.x - Number(node.x),
                offsetY: point.y - Number(node.y),
                lastEdgeCandidateCheck: 0,
                hoverEdgeId: ''
            };
            event.preventDefault();
        },
        onPointerMove(event) {
            if (!this.canvasPan.active && !this.selectionBox.active && !this._dragState && !this.connectionDraft.sourceId) return;
            this._pendingPointerMove = event;
            if (this._pointerMoveFrame !== null) return;

            if (typeof window.requestAnimationFrame === 'function') {
                this._pointerMoveFrameIsAnimation = true;
                this._pointerMoveFrame = window.requestAnimationFrame(() => this.flushPointerMove());
            } else {
                this._pointerMoveFrameIsAnimation = false;
                this._pointerMoveFrame = window.setTimeout(() => this.flushPointerMove(), 16);
            }
        },
        cancelPendingPointerMove() {
            if (this._pointerMoveFrame !== null) {
                if (this._pointerMoveFrameIsAnimation && typeof window.cancelAnimationFrame === 'function') {
                    window.cancelAnimationFrame(this._pointerMoveFrame);
                } else if (typeof window.clearTimeout === 'function') {
                    window.clearTimeout(this._pointerMoveFrame);
                }
            }
            this._pointerMoveFrame = null;
            this._pendingPointerMove = null;
        },
        flushPointerMove() {
            const event = this._pendingPointerMove;
            if (this._pointerMoveFrame !== null) {
                if (this._pointerMoveFrameIsAnimation && typeof window.cancelAnimationFrame === 'function') {
                    window.cancelAnimationFrame(this._pointerMoveFrame);
                } else if (typeof window.clearTimeout === 'function') {
                    window.clearTimeout(this._pointerMoveFrame);
                }
            }
            this._pointerMoveFrame = null;
            this._pendingPointerMove = null;
            if (event) this.processPointerMove(event);
        },
        processPointerMove(event) {
            if (this.canvasPan.active) {
                const canvas = this.$refs.canvas;
                if (canvas) {
                    if (Math.abs(event.clientX - this.canvasPan.startX) > 3 || Math.abs(event.clientY - this.canvasPan.startY) > 3) {
                        this.canvasPan.moved = true;
                    }
                    canvas.scrollLeft = Math.max(0, this.canvasPan.startScrollLeft - (event.clientX - this.canvasPan.startX));
                    canvas.scrollTop = Math.max(0, this.canvasPan.startScrollTop - (event.clientY - this.canvasPan.startY));
                }
            }
            if (this.selectionBox.active) {
                const point = this.canvasPoint(event);
                this.selectionBox.endX = point.x;
                this.selectionBox.endY = point.y;
            }
            if (this._dragState) {
                const point = this.canvasPoint(event);
                const dragState = this._dragState;
                if (dragState.nodes.length > 1) {
                    const deltaX = point.x - dragState.startX;
                    const deltaY = point.y - dragState.startY;
                    dragState.positions.forEach(position => {
                        dragState.positionById.set(position.id, {
                            x: Math.max(20, position.x + deltaX),
                            y: Math.max(50, position.y + deltaY)
                        });
                    });
                } else {
                    dragState.positionById.set(dragState.node.id, {
                        x: Math.max(20, point.x - dragState.offsetX),
                        y: Math.max(50, point.y - dragState.offsetY)
                    });
                    const now = Date.now();
                    if (now - dragState.lastEdgeCandidateCheck >= 100) {
                        const position = dragState.positionById.get(dragState.node.id);
                        const candidate = this.findEdgeAtPoint({
                            x: position.x + 110,
                            y: position.y + 46
                        }, dragState.node.id);
                        this.setNodeDragEdgeCandidate(candidate ? candidate.id : '');
                        dragState.lastEdgeCandidateCheck = now;
                    }
                }
                this.updateDraggedCanvasDom(dragState);
            }
            if (this.connectionDraft.sourceId) {
                this._connectionDraftPosition = this.canvasPoint(event);
                this.updateConnectionDraftDom();
            }
        },
        updateConnectionDraftDom() {
            const path = this.$refs && this.$refs.draftWire;
            if (path && typeof path.setAttribute === 'function') {
                path.setAttribute('d', this.draftEdgePath());
            }
        },
        clearNodeDrag() {
            this.setNodeDragEdgeCandidate('');
            this._dragState = null;
            this._dragPositionById = null;
        },
        setNodeDragEdgeCandidate(edgeId) {
            const dragState = this._dragState;
            if (!dragState || dragState.hoverEdgeId === edgeId) return;
            dragState.edgeGroupsById.forEach((element, id) => {
                element.classList.toggle('edge-insert-candidate', id === String(edgeId));
            });
            dragState.hoverEdgeId = edgeId;
        },
        updateDraggedCanvasDom(dragState) {
            const stage = this.$refs && this.$refs.stage;
            if (!stage || typeof stage.querySelectorAll !== 'function') return;

            dragState.nodes.forEach(node => {
                const position = dragState.positionById.get(node.id);
                if (!position) return;
                const element = dragState.nodeElementsById.get(String(node.id));
                if (element) {
                    element.style.left = `${position.x}px`;
                    element.style.top = `${position.y}px`;
                }
            });

            dragState.affectedEdges.forEach(edge => {
                const edgeId = String(edge.id);
                const group = dragState.edgeGroupsById.get(edgeId);
                const path = group && group.querySelector('path');
                if (path) path.setAttribute('d', this.edgePath(edge));
                const label = group && group.querySelector('text');
                if (label) {
                    label.setAttribute('x', this.edgeLabelX(edge));
                    label.setAttribute('y', this.edgeLabelY(edge));
                }
                const deleteButton = dragState.deleteButtonsByEdgeId.get(edgeId);
                const insertButton = dragState.insertButtonsByEdgeId.get(edgeId);
                if (deleteButton) Object.assign(deleteButton.style, this.edgeDeletePosition(edge));
                if (insertButton) Object.assign(insertButton.style, this.edgeInsertPosition(edge));
            });
        },
        onPointerUp(event) {
            this.flushPointerMove();
            const panMoved = !!(this.canvasPan.active && this.canvasPan.moved);
            const target = event && event.target;
            const pointerOnFormulaControl = !!(target && target.closest && target.closest('.workflow-rich-text-input, .parameter-template-actions'));
            this.canvasPan.active = false;
            this.canvasPan.moved = false;
            if (panMoved) this.suppressCanvasContextMenuUntil = Date.now() + 600;
            if (this.selectionBox.active) {
                if ((this.templateEditor && this.templateEditor.visible) || pointerOnFormulaControl) this.clearSelectionBox();
                else this.completeSelectionBox();
            }
            const dragState = this._dragState;
            if (dragState) {
                if (dragState.nodes.length === 1) {
                    const position = dragState.positionById.get(dragState.node.id);
                    const candidate = this.findEdgeAtPoint({
                        x: position.x + 110,
                        y: position.y + 46
                    }, dragState.node.id);
                    dragState.hoverEdgeId = candidate ? candidate.id : '';
                }
                dragState.nodes.forEach(node => {
                    const position = dragState.positionById.get(node.id);
                    if (position) {
                        node.x = position.x;
                        node.y = position.y;
                    }
                });
                this.updateCanvasSize();
            }
            this.clearNodeDrag();
            if (dragState?.hoverEdgeId && dragState.nodes.length === 1) {
                const edge = this.form.graph.edges.find(item => item.id === dragState.hoverEdgeId);
                if (edge) this.insertExistingNodeIntoEdge(dragState.node, edge);
            }
            if (dragState && typeof this.scheduleAutoSave === 'function') this.scheduleAutoSave();
            if (this.connectionDraft.sourceId) window.setTimeout(() => this.cancelConnection(), 0);
        },
        isHorizontalLayout() {
            return !!(this.form && this.form.graph && this.form.graph.layout &&
                this.form.graph.layout.direction === 'horizontal');
        },
        cubicPoint(start, end, t) {
            const horizontal = this.isHorizontalLayout();
            const bend = Math.max(45, horizontal ? Math.abs(end.x - start.x) / 2 : Math.abs(end.y - start.y) / 2);
            const control1 = horizontal
                ? { x: start.x + bend, y: start.y }
                : { x: start.x, y: start.y + bend };
            const control2 = horizontal
                ? { x: end.x - bend, y: end.y }
                : { x: end.x, y: end.y - bend };
            const inverse = 1 - t;
            return {
                x: inverse ** 3 * start.x + 3 * inverse ** 2 * t * control1.x + 3 * inverse * t ** 2 * control2.x + t ** 3 * end.x,
                y: inverse ** 3 * start.y + 3 * inverse ** 2 * t * control1.y + 3 * inverse * t ** 2 * control2.y + t ** 3 * end.y
            };
        },
        pointToSegmentDistance(point, start, end) {
            const deltaX = end.x - start.x;
            const deltaY = end.y - start.y;
            const denominator = deltaX * deltaX + deltaY * deltaY;
            if (!denominator) return Math.hypot(point.x - start.x, point.y - start.y);
            const ratio = Math.max(0, Math.min(1, ((point.x - start.x) * deltaX + (point.y - start.y) * deltaY) / denominator));
            return Math.hypot(point.x - (start.x + ratio * deltaX), point.y - (start.y + ratio * deltaY));
        },
        findEdgeAtPoint(point, ignoredNodeId) {
            if (!point || !this.form?.graph?.edges?.length) return null;
            let closestEdge = null;
            let closestDistance = 18;
            this.form.graph.edges.forEach(edge => {
                if (ignoredNodeId && (edge.source === ignoredNodeId || edge.target === ignoredNodeId)) return;
                const start = this.edgeStart(edge);
                const end = this.edgeEnd(edge);
                let previous = start;
                for (let step = 1; step <= 28; step++) {
                    const current = this.cubicPoint(start, end, step / 28);
                    const distance = this.pointToSegmentDistance(point, previous, current);
                    if (distance < closestDistance) {
                        closestDistance = distance;
                        closestEdge = edge;
                    }
                    previous = current;
                }
            });
            return closestEdge;
        },
        edgeStart(edge) {
            const source = this.graphNodeById.get(edge.source);
            if (!source) return { x: 0, y: 0 };
            const position = this._dragPositionById?.get(source.id) || source;
            if (this.isHorizontalLayout()) {
                const offset = source.type === 'condition'
                    ? (edge.sourceHandle === 'false' ? 46 : edge.sourceHandle === 'break' ? 79 : 13)
                    : 46;
                return { x: Number(position.x) + 220, y: Number(position.y) + offset };
            }
            const offset = source.type === 'condition'
                ? (edge.sourceHandle === 'false' ? 110 : edge.sourceHandle === 'break' ? 177 : 43)
                : 110;
            return { x: Number(position.x) + offset, y: Number(position.y) + 92 };
        },
        edgeEnd(edge) {
            const target = this.graphNodeById.get(edge.target);
            const position = target && (this._dragPositionById?.get(target.id) || target);
            if (target && target.type === 'loop-end') {
                if (this.isHorizontalLayout()) {
                    return { x: Number(position.x), y: Number(position.y) + (edge.targetHandle === 'break' ? 68 : 24) };
                }
                return { x: Number(position.x) + (edge.targetHandle === 'break' ? 149 : 71), y: Number(position.y) };
            }
            if (target && this.isHorizontalLayout()) return { x: Number(position.x), y: Number(position.y) + 46 };
            return target ? { x: Number(position.x) + 110, y: Number(position.y) } : { x: 0, y: 0 };
        },
        curvePath(start, end) {
            if (this.isHorizontalLayout()) {
                const bend = Math.max(45, Math.abs(end.x - start.x) / 2);
                return `M ${start.x} ${start.y} C ${start.x + bend} ${start.y}, ${end.x - bend} ${end.y}, ${end.x} ${end.y}`;
            }
            const bend = Math.max(45, Math.abs(end.y - start.y) / 2);
            return `M ${start.x} ${start.y} C ${start.x} ${start.y + bend}, ${end.x} ${end.y - bend}, ${end.x} ${end.y}`;
        },
        edgePath(edge) { return this.curvePath(this.edgeStart(edge), this.edgeEnd(edge)); },
        draftEdgePath() {
            if (!this.connectionDraft.sourceId) return '';
            const end = this._connectionDraftPosition || this.connectionDraft;
            return this.curvePath(this.edgeStart({ source: this.connectionDraft.sourceId, sourceHandle: this.connectionDraft.sourceHandle }), end);
        },
        edgeActionPosition(edge, offsetX) {
            const start = this.edgeStart(edge); const end = this.edgeEnd(edge);
            return {
                left: `${(start.x + end.x) / 2 + offsetX}px`,
                top: `${(start.y + end.y) / 2 - 11}px`
            };
        },
        edgeDeletePosition(edge) { return this.edgeActionPosition(edge, -25); },
        edgeInsertPosition(edge) { return this.edgeActionPosition(edge, 3); },
        edgeLabelX(edge) { const start = this.edgeStart(edge); return start.x + (this.isHorizontalLayout() ? 12 : 5); },
        edgeLabelY(edge) { const start = this.edgeStart(edge); return start.y + (this.isHorizontalLayout() ? -8 : 20); },
        autoLayout(direction) {
            if (this.editingLocked || !this.form.graph.nodes.length) return;
            const graph = this.form.graph;
            graph.layout = graph.layout && typeof graph.layout === 'object' ? graph.layout : {};
            const layoutDirection = direction === 'horizontal' ||
                (direction !== 'vertical' && graph.layout.direction === 'horizontal')
                ? 'horizontal'
                : 'vertical';
            graph.layout.direction = layoutDirection;
            const nodes = graph.nodes;
            const nodeById = new Map(nodes.map(node => [String(node.id), node]));
            const nodeIndex = new Map(nodes.map((node, index) => [String(node.id), index]));
            const trigger = nodes.find(node => String(node.type).endsWith('trigger')) || nodes[0];
            const triggerId = String(trigger.id);
            const edges = (graph.edges || [])
                .map((edge, index) => ({
                    ...edge,
                    sourceId: String(edge.source),
                    targetId: String(edge.target),
                    index
                }))
                .filter(edge => nodeById.has(edge.sourceId) && nodeById.has(edge.targetId) &&
                    edge.sourceId !== edge.targetId);
            const outgoing = new Map(nodes.map(node => [String(node.id), []]));
            const incoming = new Map(nodes.map(node => [String(node.id), []]));
            edges.forEach(edge => {
                outgoing.get(edge.sourceId).push(edge);
                incoming.get(edge.targetId).push(edge);
            });
            const edgeOrder = edge => {
                const source = nodeById.get(edge.sourceId);
                if (source && source.type === 'condition') {
                    if (edge.sourceHandle === 'true') return 0;
                    if (edge.sourceHandle === 'false') return 1;
                    if (edge.sourceHandle === 'break') return 2;
                }
                return 0;
            };
            const compareEdges = (left, right) => edgeOrder(left) - edgeOrder(right) ||
                left.index - right.index ||
                (nodeIndex.get(left.targetId) || 0) - (nodeIndex.get(right.targetId) || 0);
            outgoing.forEach(list => list.sort(compareEdges));

            // Keep the trigger-reachable graph in reading order. Condition branches are
            // deliberately visited true -> false so their semantic order remains visible.
            const preferredOrder = new Map();
            const visited = new Set();
            let preferredIndex = 0;
            const visit = nodeId => {
                if (visited.has(nodeId)) return;
                visited.add(nodeId);
                preferredOrder.set(nodeId, preferredIndex++);
                outgoing.get(nodeId).forEach(edge => visit(edge.targetId));
            };
            visit(triggerId);
            nodes.forEach(node => visit(String(node.id)));

            const reachable = new Set();
            const reachabilityQueue = [triggerId];
            while (reachabilityQueue.length) {
                const current = reachabilityQueue.shift();
                if (reachable.has(current)) continue;
                reachable.add(current);
                outgoing.get(current).forEach(edge => {
                    if (!reachable.has(edge.targetId)) reachabilityQueue.push(edge.targetId);
                });
            }

            // Use longest-path levels for a DAG. BFS puts a merge at the first available
            // level, which creates long diagonal edges and needless crossings. Legacy malformed
            // cycles fall back to the old bounded BFS behavior so auto layout always terminates.
            const level = new Map([[triggerId, 0]]);
            const indegree = new Map([...reachable].map(nodeId => [nodeId, 0]));
            edges.forEach(edge => {
                if (reachable.has(edge.sourceId) && reachable.has(edge.targetId)) {
                    indegree.set(edge.targetId, indegree.get(edge.targetId) + 1);
                }
            });
            const topologicalQueue = [...reachable].filter(nodeId => indegree.get(nodeId) === 0)
                .sort((left, right) => preferredOrder.get(left) - preferredOrder.get(right));
            const topologicalOrder = [];
            while (topologicalQueue.length) {
                const current = topologicalQueue.shift();
                topologicalOrder.push(current);
                outgoing.get(current).forEach(edge => {
                    if (!reachable.has(edge.targetId)) return;
                    const nextIndegree = indegree.get(edge.targetId) - 1;
                    indegree.set(edge.targetId, nextIndegree);
                    if (nextIndegree === 0) topologicalQueue.push(edge.targetId);
                });
            }
            if (topologicalOrder.length === reachable.size) {
                topologicalOrder.forEach(nodeId => {
                    if (nodeId === triggerId) return;
                    const predecessorLevels = incoming.get(nodeId)
                        .filter(edge => level.has(edge.sourceId))
                        .map(edge => level.get(edge.sourceId) + 1);
                    level.set(nodeId, predecessorLevels.length ? Math.max(...predecessorLevels) : 0);
                });
            } else {
                const boundedQueue = [triggerId];
                while (boundedQueue.length) {
                    const current = boundedQueue.shift();
                    outgoing.get(current).forEach(edge => {
                        if (!level.has(edge.targetId)) {
                            level.set(edge.targetId, level.get(current) + 1);
                            boundedQueue.push(edge.targetId);
                        }
                    });
                }
            }

            let disconnectedLevel = Math.max(0, ...level.values()) + 1;
            nodes.forEach(node => {
                const nodeId = String(node.id);
                if (!level.has(nodeId)) level.set(nodeId, disconnectedLevel++);
            });

            const layers = [];
            [...new Set(level.values())].sort((left, right) => left - right).forEach(layerNumber => {
                const layer = nodes.filter(node => level.get(String(node.id)) === layerNumber)
                    .map(node => String(node.id))
                    .sort((left, right) => preferredOrder.get(left) - preferredOrder.get(right) ||
                        (nodeIndex.get(left) || 0) - (nodeIndex.get(right) || 0));
                layers.push(layer);
            });
            const positions = new Map();
            const refreshPositions = () => {
                layers.forEach(layer => layer.forEach((nodeId, index) => positions.set(nodeId, index)));
            };
            refreshPositions();

            // Long edges are treated as virtual nodes during ordering: interpolate their
            // position at each crossed layer. This gives a direct edge to a later merge a
            // routing position without actually adding anything to the saved graph.
            const edgePositionAtLayer = (edge, layerNumber) => {
                const sourceLayer = level.get(edge.sourceId);
                const targetLayer = level.get(edge.targetId);
                if (sourceLayer >= targetLayer || layerNumber < sourceLayer || layerNumber > targetLayer) return null;
                const sourcePosition = positions.get(edge.sourceId);
                const targetPosition = positions.get(edge.targetId);
                if (typeof sourcePosition !== 'number' || typeof targetPosition !== 'number') return null;
                const ratio = (layerNumber - sourceLayer) / Math.max(1, targetLayer - sourceLayer);
                return sourcePosition + (targetPosition - sourcePosition) * ratio;
            };
            const median = values => {
                if (!values.length) return null;
                const sorted = values.slice().sort((left, right) => left - right);
                const middle = Math.floor(sorted.length / 2);
                return sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
            };
            const reorderLayer = (layerIndex, direction) => {
                const layer = layers[layerIndex];
                const ordered = layer.map((nodeId, stableIndex) => {
                    const referenceLayer = direction === 'down' ? layerIndex - 1 : layerIndex + 1;
                    const relatedEdges = direction === 'down' ? incoming.get(nodeId) : outgoing.get(nodeId);
                    const relatedPositions = relatedEdges
                        .map(edge => edgePositionAtLayer(edge, referenceLayer))
                        .filter(position => typeof position === 'number');
                    return {
                        nodeId,
                        stableIndex,
                        targetPosition: median(relatedPositions)
                    };
                });
                ordered.sort((left, right) => {
                    const leftPosition = left.targetPosition == null ? left.stableIndex : left.targetPosition;
                    const rightPosition = right.targetPosition == null ? right.stableIndex : right.targetPosition;
                    return leftPosition - rightPosition || left.stableIndex - right.stableIndex;
                });
                layers[layerIndex] = ordered.map(item => item.nodeId);
                refreshPositions();
            };

            // Barycenter sweeps reduce crossings between neighboring layers. A few passes are
            // enough for the small editor graphs and keep the operation responsive for large
            // imported workflows.
            for (let pass = 0; pass < 4; pass++) {
                for (let layerIndex = 1; layerIndex < layers.length; layerIndex++) {
                    reorderLayer(layerIndex, 'down');
                }
                for (let layerIndex = layers.length - 2; layerIndex > 0; layerIndex--) {
                    reorderLayer(layerIndex, 'up');
                }
            }

            const crossingScore = () => {
                let score = 0;
                for (let boundary = 0; boundary < layers.length - 1; boundary++) {
                    const activeEdges = edges.filter(edge => {
                        const sourceLayer = level.get(edge.sourceId);
                        const targetLayer = level.get(edge.targetId);
                        return sourceLayer <= boundary && targetLayer > boundary;
                    });
                    for (let leftIndex = 0; leftIndex < activeEdges.length; leftIndex++) {
                        const left = activeEdges[leftIndex];
                        const leftStart = edgePositionAtLayer(left, boundary);
                        const leftEnd = edgePositionAtLayer(left, boundary + 1);
                        if (leftStart == null || leftEnd == null) continue;
                        for (let rightIndex = leftIndex + 1; rightIndex < activeEdges.length; rightIndex++) {
                            const right = activeEdges[rightIndex];
                            const rightStart = edgePositionAtLayer(right, boundary);
                            const rightEnd = edgePositionAtLayer(right, boundary + 1);
                            if (rightStart == null || rightEnd == null) continue;
                            if ((leftStart - rightStart) * (leftEnd - rightEnd) < 0) score++;
                        }
                    }
                }
                return score;
            };

            // Resolve remaining local inversions by adjacent transposition. Unlike a global
            // sort this preserves the semantic branch order whenever swapping would not help.
            let optimizationBudget = Math.max(24, Math.min(180, nodes.length * 3));
            for (let layerIndex = 1; layerIndex < layers.length; layerIndex++) {
                if (optimizationBudget <= 0) break;
                let improved = true;
                let attempts = 0;
                while (improved && attempts++ < 3 && optimizationBudget > 0) {
                    improved = false;
                    for (let index = 0; index < layers[layerIndex].length - 1; index++) {
                        if (optimizationBudget-- <= 0) break;
                        const before = crossingScore();
                        [layers[layerIndex][index], layers[layerIndex][index + 1]] =
                            [layers[layerIndex][index + 1], layers[layerIndex][index]];
                        refreshPositions();
                        const after = crossingScore();
                        if (after < before) {
                            improved = true;
                        } else {
                            [layers[layerIndex][index], layers[layerIndex][index + 1]] =
                                [layers[layerIndex][index + 1], layers[layerIndex][index]];
                            refreshPositions();
                        }
                    }
                }
            }

            const crossSpacing = layoutDirection === 'horizontal' ? 142 : 270;
            const layerSpacing = layoutDirection === 'horizontal' ? 300 : 165;
            const maximumLayerSize = Math.max(1, ...layers.map(layer => layer.length));
            const crossCenter = layoutDirection === 'horizontal'
                ? Math.max(360, 60 + (maximumLayerSize - 1) * crossSpacing / 2)
                : Math.max(500, 80 + (maximumLayerSize - 1) * crossSpacing / 2);
            layers.forEach((layer, layerIndex) => {
                const totalCrossSize = (layer.length - 1) * crossSpacing;
                layer.forEach((nodeId, index) => {
                    const node = nodeById.get(nodeId);
                    if (layoutDirection === 'horizontal') {
                        node.x = 60 + layerIndex * layerSpacing;
                        node.y = Math.max(60, crossCenter - totalCrossSize / 2 + index * crossSpacing);
                    } else {
                        node.x = Math.max(40, crossCenter - totalCrossSize / 2 + index * crossSpacing);
                        node.y = 60 + layerIndex * layerSpacing;
                    }
                });
            });
            this.updateCanvasSize();
        },
        alignToNearbyGrid() {
            if (this.editingLocked || !this.form.graph.nodes.length) return;
            const graph = this.form.graph;
            const nodes = graph.nodes;
            const edges = graph.edges || [];
            const gridSize = 40;
            const nodeWidth = 220;
            const nodeHeight = 92;
            const nodeGap = 20;
            const maximumSearchRings = 6;
            const maximumPreferredEdgeLength = this.isHorizontalLayout() ? 440 : 360;
            const snap = value => Math.max(gridSize, Math.round((Number(value) || gridSize) / gridSize) * gridSize);
            const original = new Map(nodes.map(node => [node.id, { x: snap(node.x), y: snap(node.y) }]));
            const positions = new Map();
            const occupied = [];
            const orderedNodes = [...nodes].sort((left, right) => {
                const topDifference = (Number(left.y) || 0) - (Number(right.y) || 0);
                if (topDifference) return topDifference;
                const leftDifference = (Number(left.x) || 0) - (Number(right.x) || 0);
                return leftDifference || String(left.id).localeCompare(String(right.id));
            });
            const isFree = candidate => !occupied.some(position =>
                Math.abs(candidate.x - position.x) < nodeWidth + nodeGap &&
                Math.abs(candidate.y - position.y) < nodeHeight + nodeGap);
            const edgeLengthPenalty = (node, candidate) => edges.reduce((penalty, edge) => {
                const otherId = edge.source === node.id ? edge.target : edge.target === node.id ? edge.source : '';
                if (!otherId) return penalty;
                const other = positions.get(otherId) || original.get(otherId);
                if (!other) return penalty;
                const distance = Math.hypot(candidate.x - other.x, candidate.y - other.y);
                const excess = Math.max(0, distance - maximumPreferredEdgeLength);
                return penalty + excess * excess * 0.4;
            }, 0);

            orderedNodes.forEach(node => {
                const base = original.get(node.id);
                let best = null;
                let bestScore = Number.POSITIVE_INFINITY;
                for (let ring = 0; ring <= maximumSearchRings; ring++) {
                    for (let offsetX = -ring; offsetX <= ring; offsetX++) {
                        for (let offsetY = -ring; offsetY <= ring; offsetY++) {
                            if (ring && Math.abs(offsetX) !== ring && Math.abs(offsetY) !== ring) continue;
                            const candidate = {
                                x: Math.max(gridSize, base.x + offsetX * gridSize),
                                y: Math.max(gridSize, base.y + offsetY * gridSize)
                            };
                            if (!isFree(candidate)) continue;
                            const movement = Math.abs(candidate.x - base.x) + Math.abs(candidate.y - base.y);
                            const score = movement * 18 + edgeLengthPenalty(node, candidate);
                            if (score < bestScore) {
                                best = candidate;
                                bestScore = score;
                            }
                        }
                    }
                }
                if (!best) {
                    const rightmost = occupied.length
                        ? Math.max(...occupied.map(position => position.x + nodeWidth + nodeGap))
                        : base.x;
                    best = { x: snap(rightmost), y: base.y };
                }
                node.x = best.x;
                node.y = best.y;
                positions.set(node.id, best);
                occupied.push(best);
            });
            this.updateCanvasSize();
        },
        updateCanvasSize() {
            let maxX = 1100;
            let maxY = 680;
            this.form.graph.nodes.forEach(node => {
                maxX = Math.max(maxX, Number(node.x) + 320);
                maxY = Math.max(maxY, Number(node.y) + 210);
            });
            if (this.canvasSize.width === maxX && this.canvasSize.height === maxY) return;
            this.canvasSize = { width: maxX, height: maxY };
            if (typeof this.refreshCanvasViewport === 'function') this.refreshCanvasViewport();
        },
        fitCanvasToNodes() {
            const canvas = this.$refs && this.$refs.canvas;
            const nodes = this.form.graph.nodes || [];
            if (!canvas || !nodes.length) return false;

            const nodeWidth = 220;
            const nodeHeight = 92;
            const padding = 54;
            const positions = nodes.map(node => ({
                x: Number.isFinite(Number(node.x)) ? Number(node.x) : 0,
                y: Number.isFinite(Number(node.y)) ? Number(node.y) : 0
            }));
            const left = Math.min(...positions.map(position => position.x)) - padding;
            const top = Math.min(...positions.map(position => position.y)) - padding;
            const right = Math.max(...positions.map(position => position.x + nodeWidth)) + padding;
            const bottom = Math.max(...positions.map(position => position.y + nodeHeight)) + padding;
            const stageContentTop = this.stageContentTop ? this.stageContentTop(canvas) : 0;
            const insets = this.canvasSafeInsets || {};
            const safeLeft = Math.max(0, Number(insets.left) || 0);
            const safeRight = Math.max(0, Number(insets.right) || 0);
            const viewportWidth = Math.max(1, Number(canvas.clientWidth || 0) - safeLeft - safeRight);
            const viewportHeight = Math.max(0, Number(canvas.clientHeight || 0) - stageContentTop);
            if (viewportWidth <= 0 || viewportHeight <= 0) return false;

            const requestedZoom = Math.min(
                viewportWidth / Math.max(1, right - left),
                viewportHeight / Math.max(1, bottom - top));
            // Never round a fit value up: doing so can clip an edge node by a few pixels.
            const nextZoom = this.clampCanvasZoom(Math.floor(requestedZoom * 100) / 100);
            this.canvasZoom = nextZoom;
            const centerX = (left + right) / 2;
            const centerY = (top + bottom) / 2;
            const applyScrollPosition = () => {
                canvas.scrollLeft = Math.max(0, centerX * nextZoom - viewportWidth / 2);
                canvas.scrollTop = Math.max(0,
                    stageContentTop + centerY * nextZoom - (Number(canvas.clientHeight || 0) + stageContentTop) / 2);
                this.updateCanvasViewport();
            };
            if (typeof this.$nextTick === 'function') this.$nextTick(applyScrollPosition);
            else applyScrollPosition();
            return true;
        },
        minimapNodeStyle(node) {
            const metrics = this.minimapMetrics;
            return {
                left: `${Math.max(0, Number(node.x || 0) * metrics.scale)}px`,
                top: `${Math.max(0, Number(node.y || 0) * metrics.scale)}px`,
                width: `${Math.max(3, 220 * metrics.scale)}px`,
                height: `${Math.max(3, 92 * metrics.scale)}px`
            };
        },
        minimapEdgeStart(edge) {
            const node = this.graphNodeById.get(edge.source);
            const metrics = this.minimapMetrics;
            return { x: (Number(node?.x || 0) + 110) * metrics.scale, y: (Number(node?.y || 0) + 92) * metrics.scale };
        },
        minimapEdgeEnd(edge) {
            const node = this.graphNodeById.get(edge.target);
            const metrics = this.minimapMetrics;
            return { x: (Number(node?.x || 0) + 110) * metrics.scale, y: Number(node?.y || 0) * metrics.scale };
        },
        moveCanvasFromMinimap(event) {
            const canvas = this.$refs && this.$refs.canvas;
            const surface = event && event.currentTarget;
            if (!canvas || !surface) return;
            const metrics = this.minimapMetrics;
            const rect = surface.getBoundingClientRect();
            const worldX = Math.max(0, Math.min(metrics.width, event.clientX - rect.left)) / metrics.scale;
            const worldY = Math.max(0, Math.min(metrics.height, event.clientY - rect.top)) / metrics.scale;
            const stageContentTop = this.stageContentTop(canvas);
            const insets = this.canvasSafeInsets || {};
            const safeLeft = Math.max(0, Number(insets.left) || 0);
            const safeRight = Math.max(0, Number(insets.right) || 0);
            const usableViewportWidth = Math.max(1, Number(canvas.clientWidth || 0) - safeLeft - safeRight);
            canvas.scrollLeft = Math.max(0, worldX * this.canvasZoom - usableViewportWidth / 2);
            canvas.scrollTop = Math.max(0, stageContentTop + worldY * this.canvasZoom - (canvas.clientHeight + stageContentTop) / 2);
            this.updateCanvasViewport();
        },
        nodeSummary(node) {
            if (node.type === 'function') { const fn = this.findFunction(node.config); return fn ? fn.moduleName : ncfWorkflowText('Frontend.NeuCharWorkflow.FunctionUnavailableAlternate'); }
            if (node.type === 'interval-trigger') return this.form.scheduleMode === 'daily'
                ? `${this.form.dailyTime} ${this.form.timeZone}`
                : `${ncfWorkflowText('Frontend.NeuCharWorkflow.ValueSec').replace('{0}', this.form.intervalSeconds)}`;
            if (node.type === 'webhook-trigger') return ncfST('Frontend.NeuCharWorkflow.WaitingForAnExternalWebhookRequest');
            if (node.type === 'manual-trigger') return ncfST('Frontend.NeuCharWorkflow.RunManuallyByTheUser');
            if (node.type === 'chat-trigger') return ncfST('Frontend.NeuCharWorkflow.StartedWhenAUserSendsAMessageThroughTheChatPage');
            if (node.type === 'delay') return ncfWorkflowText('Frontend.NeuCharWorkflow.ValueSec').replace('{0}', node.config.seconds || 0);
            if (node.type === 'loop') return this.isTemplateValue(node.config?.count)
                ? ncfWorkflowText('Frontend.NeuCharWorkflow.ComputeTheCountDynamicallyWithAFormula')
                : this.isBinding(node.config?.count)
                ? ncfWorkflowText('Frontend.NeuCharWorkflow.ReadTheCountFromUpstreamUpTo100000')
                : ncfWorkflowText('Frontend.NeuCharWorkflow.RepeatSequentiallyValueTimes').replace('{0}', node.config?.count || 3);
            if (node.type === 'loop-end') return ncfWorkflowText('Frontend.NeuCharWorkflow.MarksTheBoundaryOfTheCurrentForLoopContinueCompletesOneIteration');
            if (node.type === 'sub-workflow') {
                const workflow = (this.workflows || []).find(item => Number(item.id) === Number(node.config?.workflowId || 0));
                return workflow ? ncfWorkflowText('Frontend.NeuCharWorkflow.CallValue').replace('{0}', workflow.name) : ncfWorkflowText('Frontend.NeuCharWorkflow.SelectATargetWorkflow');
            }
            if (node.type === 'code') return ncfWorkflowText('Frontend.NeuCharWorkflow.SetValueWorkflowVariables').replace('{0}', Array.isArray(node.config?.assignments) ? node.config.assignments.length : 0);
            if (node.type === 'condition') return `${node.config.operator || 'equals'} ${this.configValueLabel(node.config.right)}`;
            if (node.type === 'aggregate') return node.config.outputTemplate ? ncfWorkflowText('Frontend.NeuCharWorkflow.SummarizeAllInputsAndOutputOnce') : ncfWorkflowText('Frontend.NeuCharWorkflow.SetAggregateOutputContent');
            if (node.type === 'merge') return ncfWorkflowText('Frontend.NeuCharWorkflow.EachUpstreamInputIsSentDownstreamIndependentlyDownstreamNodesRunSeriallyIn');
            if (node.type === 'parallel') return ncfWorkflowText('Frontend.NeuCharWorkflow.SendTheSameInputToAnyNumberOfDownstreamNodesSoThe');
            if (node.type === 'console') return node.config?.printTemplate ? ncfWorkflowText('Frontend.NeuCharWorkflow.OutputToTheConsoleBelowUsingTheTemplate') : ncfWorkflowText('Frontend.NeuCharWorkflow.OutputToTheConsoleBelow');
            if (node.type === 'neubell') {
                const mode = String(node.config?.consumeMode || 'none');
                return mode === 'provider' ? ncfWorkflowText('Frontend.NeuCharWorkflow.ConsumeAllRemindersInThisSubscriptionAfterClicking')
                    : mode === 'item' ? ncfWorkflowText('Frontend.NeuCharWorkflow.ConsumeTheCurrentReminderAfterClicking') : ncfWorkflowText('Frontend.NeuCharWorkflow.ViewTheTaskOnlyAfterClicking');
            }
            if (node.type === 'human-input') return node.config?.externalResumeEnabled ? ncfWorkflowText('Frontend.NeuCharWorkflow.WaitingForHumanInputOrExternalAPIResumption') : ncfWorkflowText('Frontend.NeuCharWorkflow.WaitForHumanInput');
            if (node.type === 'end') return ncfWorkflowText('Frontend.NeuCharWorkflow.TheWorkflowEndsHere');
            return node.type === 'agent-group' ? ncfWorkflowText('Frontend.NeuCharWorkflow.AgentGroup') : node.type === 'agent' ? ncfWorkflowText('Frontend.NeuCharWorkflow.StandaloneAgent') : node.type === 'a2a' ? ncfWorkflowText('Frontend.NeuCharWorkflow.RemoteATwoAAgent') : node.type;
        },
        nodeValidationError(node) {
            if (!node || !this.validation || !Array.isArray(this.validation.nodeIds)) return '';
            return this.validation.nodeIds.includes(node.id) ? String(this.validation.message || '') : '';
        },
        extractValidationNodeIds(message) {
            const text = String(message || '');
            const nodes = this.form && this.form.graph && Array.isArray(this.form.graph.nodes)
                ? this.form.graph.nodes
                : [];
            if (!text || !nodes.length) return [];
            const labels = [];
            const pattern = /\u8282\u70b9[\u201c"']([^\u201d"']+)[\u201d"']/g;
            let match;
            while ((match = pattern.exec(text)) !== null) labels.push(match[1]);
            return [...new Set(labels
                .map(label => nodes.find(node => String(node.id) === label || String(node.name || '') === label)?.id)
                .filter(Boolean))];
        },
        inferValidationNodeIds(message) {
            const directMatches = this.extractValidationNodeIds(message);
            if (directMatches.length) return directMatches;
            const nodes = this.form && this.form.graph && Array.isArray(this.form.graph.nodes)
                ? this.form.graph.nodes
                : [];
            if (/\u672a\u8fde\u63a5\u5230\u89e6\u53d1\u5668/.test(String(message || '')) && typeof this.getDisconnectedNodes === 'function') {
                return this.getDisconnectedNodes().map(node => node.id);
            }
            if (/\u89e6\u53d1\u5668\u8282\u70b9\u7c7b\u578b\u65e0\u6548/.test(String(message || ''))) {
                return nodes.filter(node => String(node.type || '').endsWith('trigger')).map(node => node.id);
            }
            if (/\u5fc5\u987b\u4e14\u53ea\u80fd\u5305\u542b\u4e00\u4e2a\u89e6\u53d1\u5668/.test(String(message || ''))) {
                return nodes.filter(node => String(node.type || '').endsWith('trigger')).map(node => node.id);
            }
            return [];
        },
        validationIssueFromError(error, fallback) {
            const responseData = error && error.response ? error.response.data : error;
            let message = '';
            let nodeIds = [];
            if (typeof responseData === 'string') {
                message = responseData;
            } else if (responseData && typeof responseData === 'object') {
                message = responseData.message || responseData.detail || responseData.title || responseData.error || '';
                const validation = responseData.validation || responseData.errors;
                const rawNodeIds = responseData.nodeIds || responseData.nodeId ||
                    (validation && (validation.nodeIds || validation.nodeId));
                nodeIds = Array.isArray(rawNodeIds) ? rawNodeIds : (rawNodeIds ? [rawNodeIds] : []);
                if (!message && validation && typeof validation === 'object' && !Array.isArray(validation)) {
                    message = Object.values(validation).flat().join('；');
                }
            }
            if (!message && typeof error === 'string') message = error;
            message = String(message || fallback || ncfWorkflowText('Frontend.NeuCharWorkflow.NodeValidationFailed'));
            nodeIds = [...new Set(nodeIds.map(nodeId => String(nodeId)).filter(Boolean))];
            return {
                message,
                nodeIds: [...new Set([...nodeIds, ...this.inferValidationNodeIds(message)])]
            };
        },
        showValidationIssue(error, fallback, options) {
            options = options || {};
            const issue = error && typeof error === 'object' && typeof error.message === 'string' && Array.isArray(error.nodeIds)
                ? error
                : this.validationIssueFromError(error, fallback);
            const nodeIds = options.nodeIds || issue.nodeIds || [];
            this.validation = {
                message: issue.message,
                nodeIds,
                source: options.source || ''
            };
            if (options.focus !== false && nodeIds.length) {
                this.focusValidationIssue(nodeIds[0]);
            }
            return { ...issue, nodeIds };
        },
        clearValidationIssue() {
            this.validation = { message: '', nodeIds: [], source: '' };
        },
        focusValidationIssue(issue) {
            const nodeId = typeof issue === 'string' ? issue : issue && issue.nodeId;
            const node = this.form.graph.nodes.find(item => item.id === nodeId);
            if (!node) return false;
            this.setSelectedNodes([node]);
            const focus = () => {
                const canvas = this.$refs && this.$refs.canvas;
                if (!canvas) return;
                const insets = this.canvasSafeInsets || {};
                const safeLeft = Math.max(0, Number(insets.left) || 0);
                const safeRight = Math.max(0, Number(insets.right) || 0);
                const stageContentTop = this.stageContentTop ? this.stageContentTop(canvas) : 0;
                const usableWidth = Math.max(1, Number(canvas.clientWidth || 0) - safeLeft - safeRight);
                const nodeCenterX = (Number(node.x || 0) + 110) * this.canvasZoom;
                const nodeCenterY = (Number(node.y || 0) + 46) * this.canvasZoom;
                canvas.scrollLeft = Math.max(0, safeLeft + nodeCenterX - usableWidth / 2);
                canvas.scrollTop = Math.max(0,
                    stageContentTop + nodeCenterY - (Number(canvas.clientHeight || 0) + stageContentTop) / 2);
                this.updateCanvasViewport();
            };
            if (typeof this.$nextTick === 'function') this.$nextTick(focus);
            else focus();
            return true;
        },
        nodeState(node) { return this.run.nodeStates[node.id] || ''; },
        functionParameters(fn) { return NeuCharWorkflowUi.normalizeParameterSchema(NeuCharWorkflowUi.parseJson(fn.parameterSchemaJson, [])); },
        connectorActionOptionInstanceId(option) {
            const bindData = option && option.bindData;
            return bindData && typeof bindData === 'object'
                ? String(bindData.instanceId || bindData.InstanceId || '').trim()
                : '';
        },
        parameterOptions(node, parameter) {
            const options = Array.isArray(parameter?.options) ? parameter.options : [];
            if (node === this.selectedNode) {
                const cachedOptions = this.selectedNodeParameterOptions.get(String(parameter?.name || '').toLowerCase());
                if (cachedOptions) return cachedOptions;
            }

            const scopedOptions = options.filter(option => this.connectorActionOptionInstanceId(option));
            if (!scopedOptions.length || !node?.config?.parameters) return options;

            const fn = this.findFunction(node.config);
            const parameters = fn ? this.functionParameters(fn) : [];
            const instanceParameter = parameters.find(item =>
                String(item?.name || '').toLowerCase() === 'instanceid');
            if (!instanceParameter) return options;

            const instanceValue = node.config.parameters[instanceParameter.name];
            if (this.isBinding(instanceValue) || this.isTemplateValue(instanceValue)) return options;
            const instanceId = String(instanceValue || '').trim();
            if (!instanceId) return options;

            return options.filter(option =>
                this.connectorActionOptionInstanceId(option).toLowerCase() === instanceId.toLowerCase());
        },
        parameterOptionKey(option, index) {
            const value = String(option?.value || '');
            const instanceId = this.connectorActionOptionInstanceId(option);
            return `${instanceId}|${value}|${index}`;
        },
        handleFunctionParameterChange(node, parameter) {
            if (this.editingLocked ||
                !node?.config?.parameters ||
                String(parameter?.name || '').toLowerCase() !== 'instanceid') {
                return;
            }

            const fn = this.findFunction(node.config);
            const actionParameter = (fn ? this.functionParameters(fn) : []).find(item =>
                String(item?.name || '').toLowerCase() === 'actionkey');
            if (!actionParameter) return;

            const actionValue = node.config.parameters[actionParameter.name];
            if (this.isBinding(actionValue) || this.isTemplateValue(actionValue) ||
                !String(actionValue || '').trim()) {
                return;
            }

            const actionIsAvailable = this.parameterOptions(node, actionParameter)
                .some(option => String(option?.value || '').toLowerCase() === String(actionValue).toLowerCase());
            if (!actionIsAvailable) {
                this.$set(node.config.parameters, actionParameter.name, '');
            }
        },
        parameterDisplayName(parameter, index) {
            const title = String(parameter?.title || '').trim();
            const name = String(parameter?.name || '').trim();
            return title || name || ncfWorkflowText('Frontend.NeuCharWorkflow.ParameterValue').replace('{0}', Number(index || 0) + 1);
        },
        hasParameterFieldName(parameter) {
            const title = String(parameter?.title || '').trim();
            const name = String(parameter?.name || '').trim();
            return !!title && !!name && title !== name;
        },
        parameterDescription(parameter) { return String(parameter?.description || '').trim(); },
        findFunction(config) {
            return this.functions.find(fn => (Number(config.functionId || 0) > 0 && Number(fn.id) === Number(config.functionId)) ||
                (String(fn.moduleUid).toLowerCase() === String(config.moduleUid || '').toLowerCase() &&
                 String(fn.functionKey).toLowerCase() === String(config.functionKey || '').toLowerCase()));
        },
        workflowObjectEditUrl(object) {
            if (!object) return '';
            const declaredUrl = String(object.editUrl || '');
            if (declaredUrl.startsWith('/') && !declaredUrl.startsWith('//')) return declaredUrl;
            if (String(object.providerId || '').toLowerCase() === 'agents-manager') {
                const objectId = String(object.objectId || '');
                if (objectId.startsWith('agent:')) return `/Admin/AgentsManager/Index#tab=first&view=edit&agentId=${encodeURIComponent(objectId.substring(6))}`;
                if (objectId.startsWith('group:')) return `/Admin/AgentsManager/Index#tab=second&view=edit&groupId=${encodeURIComponent(objectId.substring(6))}`;
                if (objectId.startsWith('a2a:')) return `/Admin/AgentsManager/Index#tab=remoteA2A&view=edit&remoteAgentId=${encodeURIComponent(objectId.substring(4))}`;
            }
            return '';
        },
        workflowObjectInfo(object) {
            if (!object) return [];
            const metadata = object.metadata || {};
            const rows = [
                { label: ncfWorkflowText('Frontend.NeuCharWorkflow.NodeType'), value: metadata.type || this.objectKindLabel(object) },
                { label: ncfWorkflowText('Frontend.NeuCharWorkflow.Status'), value: object.enabled ? `${ncfWorkflowText('Frontend.NeuCharWorkflow.Available')} / ${ncfWorkflowText('Frontend.NeuCharWorkflow.Enabled')}` : `${ncfWorkflowText('Frontend.NeuCharWorkflow.Unavailable')} / ${ncfWorkflowText('Frontend.NeuCharWorkflow.Disabled')}` },
                { label: ncfWorkflowText('Frontend.NeuCharWorkflow.Description'), value: object.description || '' }
            ];
            if (metadata.promptCode) rows.push({ label: 'Prompt Code', value: metadata.promptCode });
            if (metadata.functionCallNames) rows.push({ label: 'Function Calls', value: metadata.functionCallNames });
            if (metadata.knowledgeBaseId) rows.push({ label: ncfWorkflowText('Frontend.NeuCharWorkflow.KnowledgeBaseID'), value: metadata.knowledgeBaseId });
            if (metadata.state) rows.push({ label: ncfWorkflowText('Frontend.NeuCharWorkflow.GroupStatus'), value: metadata.state });
            return rows;
        },
        workflowModelLabel(model) {
            if (!model) return '';
            const alias = String(model.alias || model.modelId || `AIModel #${model.id}`);
            const deployment = String(model.deploymentName || model.modelId || '');
            return deployment && deployment !== alias ? `${alias} (${deployment})` : alias;
        },
        workflowModelPlatformLabel(model) {
            const platforms = {
                1: 'OpenAI',
                2: 'Azure OpenAI',
                3: 'Hugging Face',
                4: 'NeuCharAI'
            };
            return platforms[Number(model?.aiPlatform)] || `${ncfWorkflowText('Frontend.NeuCharWorkflow.Platform')} ${model?.aiPlatform ?? ncfWorkflowText('Frontend.NeuCharWorkflow.Unknown')}`;
        },
        openWorkflowObjectEditor(object) {
            const url = this.workflowObjectEditUrl(object);
            if (!url) return;
            const editor = window.open(url, '_blank', 'noopener,noreferrer');
            if (editor) editor.opener = null;
        },
        functionAnchorId(fn) {
            const functionKey = String(fn?.functionKey || fn?.name || '').trim();
            return functionKey ? `function-${encodeURIComponent(functionKey)}` : '';
        },
        functionPageUrl(fn, action) {
            const moduleUid = String(fn?.moduleUid || '').trim();
            const functionKey = String(fn?.functionKey || '').trim();
            if (!moduleUid || !functionKey) return '';
            const pageAction = action === 'run' ? 'run' : 'settings';
            const anchor = `function-${encodeURIComponent(functionKey)}`;
            return `/Admin/XncfModule/Start/?uid=${encodeURIComponent(moduleUid)}&functionKey=${encodeURIComponent(functionKey)}&action=${pageAction}#${anchor}`;
        },
        openFunctionPage(fn, action) {
            const url = this.functionPageUrl(fn, action);
            if (!url) return;
            const page = window.open(url, '_blank', 'noopener,noreferrer');
            if (page) page.opener = null;
        },
        functionIdentity(fn) { return `${String(fn.moduleUid).toLowerCase()}|${String(fn.functionKey).toLowerCase()}`; },
        loadPinnedFunctions() {
            try { this.pinnedFunctions = JSON.parse(localStorage.getItem('ncf.neucharworkflow.pins') || '[]'); }
            catch { this.pinnedFunctions = []; }
        },
        isPinned(fn) { return this.pinnedFunctions.includes(this.functionIdentity(fn)); },
        togglePin(fn) {
            const key = this.functionIdentity(fn);
            this.pinnedFunctions = this.isPinned(fn)
                ? this.pinnedFunctions.filter(item => item !== key)
                : [...this.pinnedFunctions, key];
            localStorage.setItem('ncf.neucharworkflow.pins', JSON.stringify(this.pinnedFunctions));
        },
        upstreamNodes(targetNode) {
            if (!targetNode) return [];
            const ids = new Set(); const queue = [targetNode.id];
            while (queue.length) {
                const current = queue.shift();
                this.form.graph.edges.filter(edge => edge.target === current).forEach(edge => {
                    if (!ids.has(edge.source)) { ids.add(edge.source); queue.push(edge.source); }
                });
            }
            return this.form.graph.nodes.filter(node => ids.has(node.id));
        },
        observedOutputIdentity(node) {
            const config = node?.config || {};
            return [node?.type || '', config.moduleUid || '', config.functionKey || '',
                config.providerId || '', config.objectId || ''].join('|');
        },
        observedOutputFields(node) {
            const identity = this.observedOutputIdentity(node);
            const schema = (this.observedOutputSchemas || []).find(item =>
                item && item.nodeId === node?.id && item.identity === identity);
            if (!schema || !Array.isArray(schema.fields)) return [];
            return schema.fields.map(field => ({
                ...field,
                sourceKind: 'observed-output',
                observed: true
            }));
        },
        withObservedOutputFields(node, fields) {
            const knownPaths = new Set(fields.map(field => field.path));
            return [...fields, ...this.observedOutputFields(node).filter(field => !knownPaths.has(field.path))];
        },
        nodeOutputFields(node, visited) {
            visited = visited || new Set();
            if (!node || visited.has(node.id)) return [{ path: '$', label: ncfWorkflowText('Frontend.NeuCharWorkflow.NodeOutput'), typeName: 'any', isArray: false, requiresIndex: false }];
            visited.add(node.id);
            if (node.type === 'function') {
                const fn = this.findFunction(node.config);
                const outputFields = (fn && fn.output && Array.isArray(fn.output.fields))
                    ? fn.output.fields
                    : [{ path: '$', label: ncfWorkflowText('Frontend.NeuCharWorkflow.Output'), typeName: 'any', isArray: false, requiresIndex: false }];
                return this.withObservedOutputFields(node, [...outputFields, ...this.functionSelectionInputFields(fn)]);
            }
            if (node.type === 'aggregate') {
                const rawArray = String(node.config?.outputTemplate || '').trim() === '{{input}}';
                return this.withObservedOutputFields(node,
                    [{ path: '$', label: rawArray ? ncfWorkflowText('Frontend.NeuCharWorkflow.MultipleUpstreamInputsAndOutputContent') : ncfWorkflowText('Frontend.NeuCharWorkflow.OneAggregatedResult'), typeName: 'any', isArray: rawArray, requiresIndex: false }]);
            }
            if (node.type === 'merge') return this.withObservedOutputFields(node,
                [{ path: '$', label: ncfWorkflowText('Frontend.NeuCharWorkflow.InputPort'), typeName: 'any', isArray: false, requiresIndex: false }]);
            const observed = this.observedOutputFields(node);
            if (observed.length) return observed;
            if (node.type === 'webhook-trigger') {
                const parameters = this.form.webhookParameters || [];
                return parameters.length
                    ? parameters.filter(parameter => String(parameter.name || '').trim()).map(parameter => ({ path: `$.${String(parameter.name).trim()}`, label: parameter.name, typeName: 'any', isArray: false, requiresIndex: false }))
                    : [{ path: '$', label: ncfWorkflowText('Frontend.NeuCharWorkflow.InputParameters'), typeName: 'object', isArray: false, requiresIndex: false }];
            }
            if (['manual-trigger', 'interval-trigger', 'webhook-trigger', 'chat-trigger', 'agent', 'agent-group', 'a2a', 'sub-workflow', 'human-input'].includes(node.type)) return [{ path: '$', label: ncfWorkflowText('Frontend.NeuCharWorkflow.Text'), typeName: 'string', isArray: false, requiresIndex: false }];
            const incoming = this.form.graph.edges.find(edge => edge.target === node.id);
            const source = incoming && this.form.graph.nodes.find(item => item.id === incoming.source);
            return source ? this.nodeOutputFields(source, visited) : [{ path: '$', label: ncfWorkflowText('Frontend.NeuCharWorkflow.NodeOutput'), typeName: 'any', isArray: false, requiresIndex: false }];
        },
        functionSelectionInputFields(fn) {
            if (!fn) return [];
            return this.functionParameters(fn)
                .filter(parameter => [1, 2].includes(Number(parameter.parameterType)) &&
                    String(parameter.name || '').trim() && !parameter.hasSyntheticName)
                .map(parameter => {
                    const isMultiple = Number(parameter.parameterType) === 2;
                    const options = Array.isArray(parameter.options) ? parameter.options : [];
                    const optionNames = options
                        .map(option => String(option.text || option.value || '').trim())
                        .filter(Boolean)
                        .slice(0, 3);
                    const optionSuffix = optionNames.length
                        ? `：${optionNames.join('、')}${options.length > optionNames.length ? '…' : ''}`
                        : `; ${ncfWorkflowText('Frontend.NeuCharWorkflow.OptionMetadataIsUnavailable')}`;
                    const shape = this.expectedShape(parameter);
                    return {
                        path: `$.__functionInput.${parameter.name}`,
                        label: `${ncfWorkflowText('Frontend.NeuCharWorkflow.PreloadedInputSelection')} · ${this.parameterDisplayName(parameter)}（${isMultiple ? ncfWorkflowText('Frontend.NeuCharWorkflow.Multiple') : ncfWorkflowText('Frontend.NeuCharWorkflow.Single')}${optionSuffix}）`,
                        typeName: shape.typeName,
                        isArray: shape.isArray,
                        requiresIndex: false,
                        sourceKind: 'function-selection',
                        sourceParameterName: parameter.name
                    };
                });
        },
        upstreamOutputOptions(parameter) {
            return this.upstreamNodes(this.selectedNode).map(node => ({
                value: node.id,
                label: node.name,
                children: this.nodeOutputFields(node).map(field => ({
                    value: field.path,
                    label: `${field.label} · ${field.typeName}${field.isArray ? '[]' : ''}${field.observed ? ' · ' + ncfWorkflowText('Frontend.NeuCharWorkflow.ObservedAtRuntime') : ''}`
                }))
            })).filter(option => option.children.length);
        },
        isBinding(value) { return !!(value && typeof value === 'object' && !Array.isArray(value) && value.$source); },
        isTemplateValue(value) {
            return !!(value && typeof value === 'object' && !Array.isArray(value) &&
                value.$template && typeof value.$template === 'object');
        },
        templateFor(value) {
            return this.isTemplateValue(value) ? value.$template : null;
        },
        canUseTemplate(parameter) {
            return Number(parameter?.parameterType) === 0 && !this.expectedShape(parameter).isArray;
        },
        formulaValueText(value) {
            const template = this.templateFor(value);
            if (template) return String(template.text || '');
            if (value == null) return '';
            if (typeof value === 'string') return value;
            if (typeof value === 'object') {
                try { return JSON.stringify(value); } catch { return String(value); }
            }
            return String(value);
        },
        runtimeTextLength(value) {
            return this.formulaValueText(value).length;
        },
        isPureFormulaExpression(text) {
            const trimmed = String(text || '').trim();
            return /^\{\{=[\s\S]*\}\}$/.test(trimmed);
        },
        inferredFormulaType(text) {
            if (!this.isPureFormulaExpression(text)) return 'string';
            const expression = String(text).trim().slice(3, -2).trim();
            if (/^(toNumber|toInt|toLong|toDecimal)\s*\(/i.test(expression) ||
                /^[+-]?(?:\d+(?:\.\d+)?|\.\d+)$/.test(expression)) return 'number';
            if (/^toBool\s*\(/i.test(expression) || /^(true|false)$/i.test(expression)) return 'boolean';
            if (/^toString\s*\(/i.test(expression) || /^(['"]).*\1$/s.test(expression)) return 'string';
            return 'any';
        },
        formulaParameterCompatibility(parameter, value) {
            const expected = this.expectedShape(parameter);
            if (expected.isArray || ['any', 'object', 'string'].includes(expected.typeName)) return null;
            const text = this.formulaValueText(value);
            if (!text.includes('{{=')) return null;
            if (!this.isPureFormulaExpression(text)) {
                return {
                    level: 'danger',
                    text: ncfWorkflowText('Frontend.NeuCharWorkflow.TheTargetParameterRequiresValueTheConversionFormulaMustOccupyTheEntire')
                        .replace('{0}', expected.typeName)
                        .replace('{1}', expected.typeName === 'boolean' ? 'toBool' : 'toInt')
                };
            }
            const actual = this.inferredFormulaType(text);
            if (actual !== 'any' && actual !== expected.typeName) {
                return { level: 'warning', text: ncfWorkflowText('Frontend.NeuCharWorkflow.PureFormulaResultIsValueButTheTargetParameterRequiresValue').replace('{0}', actual).replace('{1}', expected.typeName) };
            }
            return {
                level: 'success',
                text: actual === 'any'
                    ? ncfWorkflowText('Frontend.NeuCharWorkflow.PureFormulaModePreservesTheRuntimeTypeTheTargetParameterRequiresValue').replace('{0}', expected.typeName)
                    : ncfWorkflowText('Frontend.NeuCharWorkflow.PureFormulaResultValueTargetParameterValue').replace('{0}', actual).replace('{1}', expected.typeName)
            };
        },
        functionParameterFormulaHelp(parameter) {
            const expected = this.expectedShape(parameter);
            const basic = ncfWorkflowText('Frontend.NeuCharWorkflow.YouCanUseValueToReferenceTheCurrentInputOrOpenThe');
            if (expected.isArray || ['any', 'object', 'string'].includes(expected.typeName)) return `${basic} ${ncfWorkflowText('Frontend.NeuCharWorkflow.AndSimilarRestrictedExpressionsArbitraryJavaScriptIsNotExecuted')}`;
            const converter = expected.typeName === 'boolean' ? 'toBool' : 'toInt';
            return `${basic} ${ncfWorkflowText('Frontend.NeuCharWorkflow.TheTargetParameterRequiresValueTheConversionFormulaMustOccupyTheEntire').replace('{0}', expected.typeName).replace('{1}', converter)}`;
        },
        createSourceBinding(selection) {
            if (!selection || selection.length < 2) return null;
            const source = this.form.graph.nodes.find(item => item.id === selection[0]);
            const field = source && this.nodeOutputFields(source).find(item => item.path === selection[1]);
            if (!source || !field) return null;
            return {
                nodeId: source.id,
                path: field.path,
                sourceType: field.typeName,
                isArray: !!field.isArray,
                requiresIndex: !!field.requiresIndex,
                sourceKind: field.sourceKind || 'output',
                sourceParameterName: field.sourceParameterName || null,
                collectionIndex: null,
                itemIndex: null
            };
        },
        templateBindingLabel(binding) {
            const source = this.form.graph.nodes.find(node => node.id === binding?.nodeId);
            const field = source && this.nodeOutputFields(source).find(item => item.path === (binding.path || '$'));
            return source && field ? `${source.name} · ${field.label}` : ncfWorkflowText('Frontend.NeuCharWorkflow.InvalidUpstreamSource');
        },
        templatePlaceholder(token) { return `{{${String(token || '')}}}`; },
        templateUsesBindingToken(text, token) {
            const value = String(text || '');
            if (value.includes(this.templatePlaceholder(token))) return true;
            const escapedToken = String(token || '').replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
            if (!escapedToken) return false;
            const tokenPattern = new RegExp(`(^|[^A-Za-z0-9_])${escapedToken}(?=$|[^A-Za-z0-9_])`, 'i');
            let position = 0;
            while (true) {
                const start = value.indexOf('{{=', position);
                if (start < 0) return false;
                const end = value.indexOf('}}', start + 3);
                if (end < 0) return false;
                if (tokenPattern.test(value.substring(start + 3, end))) return true;
                position = end + 2;
            }
        },
        openTemplateEditorForValue(node, currentValue, options = {}) {
            if (this.editingLocked || !node) return;
            if (this.isBinding(currentValue)) return;
            this.clearCanvasPointerInteraction();
            const template = this.templateFor(currentValue);
            this.templateEditor = {
                visible: true,
                nodeId: node.id,
                configKey: options.configKey || '',
                parameterName: options.parameterName || '',
                targetType: options.targetType || 'node',
                assignmentIndex: Number.isInteger(options.assignmentIndex) ? options.assignmentIndex : -1,
                fieldLabel: options.fieldLabel || options.configKey || '',
                allowBindings: options.allowBindings !== false,
                text: template ? String(template.text || '') : (typeof currentValue === 'string' ? currentValue : ''),
                bindings: template && Array.isArray(template.bindings)
                    ? template.bindings.filter(item => item && item.source).map(item => ({
                        token: String(item.token || ''),
                        source: { ...item.source }
                    }))
                    : [],
                pendingSelection: [],
                selectionStart: 0,
                selectionEnd: 0
            };
        },
        openNodeTemplateEditor(node, configKey, options = {}) {
            if (!node || !configKey) return;
            this.openTemplateEditorForValue(node, node.config?.[configKey], {
                ...options,
                configKey,
                targetType: 'node'
            });
        },
        openParameterTemplateEditor(node, parameter) {
            if (this.editingLocked || !node || !parameter || !this.canUseTemplate(parameter)) return;
            const currentValue = node.config.parameters?.[parameter.name];
            this.openTemplateEditorForValue(node, currentValue, {
                configKey: 'parameters',
                parameterName: parameter.name,
                fieldLabel: `${this.parameterDisplayName(parameter)}${ncfWorkflowText('Frontend.NeuCharWorkflow.Text')}`,
                allowBindings: true,
                targetType: 'parameter'
            });
        },
        openCodeAssignmentTemplateEditor(node, assignmentIndex) {
            if (this.editingLocked || !node || !Array.isArray(node.config?.assignments)) return;
            const assignment = node.config.assignments[assignmentIndex];
            if (!assignment) return;
            this.openTemplateEditorForValue(node, assignment.value, {
                configKey: 'assignments',
                assignmentIndex,
                fieldLabel: ncfWorkflowText('Frontend.NeuCharWorkflow.VariableAssignmentValue').replace('{0}', assignment.name || '').trim(),
                allowBindings: false,
                targetType: 'code-assignment'
            });
        },
        normalizeTemplateBindings(text, bindings) {
            const kept = [];
            const tokens = new Set();
            const value = String(text || '');
            (Array.isArray(bindings) ? bindings : []).forEach(item => {
                const token = String(item?.token || '').trim();
                if (!item?.source || !/^[A-Za-z][A-Za-z0-9_-]{0,63}$/.test(token) || tokens.has(token.toLowerCase())) return;
                if (!this.templateUsesBindingToken(value, token)) return;
                tokens.add(token.toLowerCase());
                kept.push({ token, source: { ...item.source } });
            });
            return kept;
        },
        appendTemplateBinding(selection) {
            const source = this.createSourceBinding(selection);
            this.templateEditor.pendingSelection = [];
            if (!source) return;
            let index = this.templateEditor.bindings.length + 1;
            let token = `value_${index}`;
            while (this.templateEditor.bindings.some(item => item.token === token)) {
                index += 1;
                token = `value_${index}`;
            }
            const placeholder = `{{${token}}}`;
            const separator = this.templateEditor.text && !/\s$/.test(this.templateEditor.text) ? ' ' : '';
            this.templateEditor.text += `${separator}${placeholder}`;
            this.templateEditor.bindings.push({ token, source });
        },
        templateEditorInputElement() {
            const input = this.$refs && this.$refs.templateEditorInput;
            if (!input) return null;
            if (input.$refs && (input.$refs.textarea || input.$refs.input)) return input.$refs.textarea || input.$refs.input;
            if (input.$el && input.$el.querySelector) return input.$el.querySelector('textarea,input');
            return null;
        },
        captureTemplateSelection() {
            const input = this.templateEditorInputElement();
            if (!input || typeof input.selectionStart !== 'number') return;
            this.templateEditor.selectionStart = input.selectionStart;
            this.templateEditor.selectionEnd = input.selectionEnd;
        },
        insertTemplateFormula(formula) {
            if (this.editingLocked || !formula) return;
            const text = String(this.templateEditor.text || '');
            const max = text.length;
            const start = Math.max(0, Math.min(Number(this.templateEditor.selectionStart) || 0, max));
            const end = Math.max(start, Math.min(Number(this.templateEditor.selectionEnd) || start, max));
            const selected = text.slice(start, end);
            const wholeFormula = selected.match(/^\s*\{\{=\s*([\s\S]*?)\s*\}\}\s*$/);
            let replacementStart = start;
            let replacementEnd = end;
            let selectedArgument = wholeFormula ? wholeFormula[1].trim() : selected;
            if (!wholeFormula) {
                const formulaStart = text.lastIndexOf('{{=', start);
                const formulaEndOffset = text.indexOf('}}', end);
                const formulaPrefix = formulaStart >= 0 ? text.slice(formulaStart + 3, start) : '';
                const formulaSuffix = formulaEndOffset >= 0 ? text.slice(end, formulaEndOffset) : '';
                if (formulaStart >= 0 &&
                    formulaEndOffset >= 0 &&
                    /^\s*$/.test(formulaPrefix) &&
                    /^\s*$/.test(formulaSuffix)) {
                    replacementStart = formulaStart;
                    replacementEnd = formulaEndOffset + 2;
                    selectedArgument = selected.trim();
                }
            }
            const argumentsText = Array.from({ length: Number(formula.arity) || 0 }, (_, index) =>
                index === 0 && selectedArgument ? selectedArgument : '');
            const snippet = `{{= ${formula.name}(${argumentsText.join(', ')}) }}`;
            this.templateEditor.text = text.slice(0, replacementStart) + snippet + text.slice(replacementEnd);
            this.templateEditor.selectionStart = replacementStart;
            this.templateEditor.selectionEnd = replacementStart + snippet.length;
            if (typeof this.$nextTick !== 'function') return;
            this.$nextTick(() => {
                const input = this.templateEditorInputElement();
                if (!input || typeof input.focus !== 'function') return;
                input.focus();
                if (typeof input.setSelectionRange === 'function') {
                    input.setSelectionRange(this.templateEditor.selectionStart, this.templateEditor.selectionEnd);
                }
            });
        },
        removeTemplateBinding(token) {
            const placeholder = `{{${token}}}`;
            this.templateEditor.text = String(this.templateEditor.text || '').split(placeholder).join('');
            this.templateEditor.bindings = this.templateEditor.bindings.filter(item => item.token !== token);
        },
        saveParameterTemplate() {
            const editor = this.templateEditor;
            const node = this.form.graph.nodes.find(item => item.id === editor.nodeId);
            const isAssignment = editor.targetType === 'code-assignment';
            const isParameter = !isAssignment && (!editor.configKey || editor.configKey === 'parameters');
            const target = isAssignment
                ? node?.config?.assignments?.[editor.assignmentIndex]
                : isParameter ? node?.config?.parameters : node?.config;
            const targetKey = isAssignment ? 'value' : isParameter ? editor.parameterName : editor.configKey;
            if (!node || !targetKey || !target) {
                editor.visible = false;
                return;
            }
            const text = String(editor.text || '');
            const bindings = editor.allowBindings === false
                ? []
                : this.normalizeTemplateBindings(text, editor.bindings);
            const hasTemplate = bindings.length > 0 ? true : text.includes('{{=');
            this.$set(target, targetKey,
                hasTemplate ? { $template: { text, bindings } } : text);
            editor.visible = false;
        },
        parameterTemplateSummary(value) {
            const template = this.templateFor(value);
            const text = String(template?.text || '');
            return text.length > 96 ? `${text.substring(0, 96)}…` : (text || ncfWorkflowText('Frontend.NeuCharWorkflow.EmptyText'));
        },
        parameterTemplateBindings(value) {
            const template = this.templateFor(value);
            return template && Array.isArray(template.bindings) ? template.bindings : [];
        },
        resetNodeTemplateManual(node, configKey) {
            if (!node || !node.config || !configKey) return;
            this.$set(node.config, configKey, '');
        },
        bindingFor(node, parameter) { return node && node.config.parameters && this.isBinding(node.config.parameters[parameter.name]) ? node.config.parameters[parameter.name].$source : null; },
        resolvedBindingFor(node, parameter) {
            const binding = this.bindingFor(node, parameter);
            if (!binding) return null;
            const source = this.form.graph.nodes.find(item => item.id === binding.nodeId);
            const field = source && this.nodeOutputFields(source).find(item => item.path === (binding.path || '$'));
            return field ? { ...binding, sourceType: field.typeName, isArray: !!field.isArray, requiresIndex: !!field.requiresIndex } : binding;
        },
        bindingSelection(node, parameter) {
            const binding = this.bindingFor(node, parameter);
            return binding ? [binding.nodeId, binding.path || '$'] : [];
        },
        setParameterBinding(node, parameter, selection) {
            if (!selection || selection.length < 2) { this.resetParameterManual(node, parameter); return; }
            const source = this.createSourceBinding(selection);
            if (!source) return;
            this.$set(node.config.parameters, parameter.name, {
                $source: source
            });
        },
        resetParameterManual(node, parameter) {
            const ui = typeof NeuCharWorkflowUi !== 'undefined' ? NeuCharWorkflowUi : null;
            const value = ui && typeof ui.defaultParameterValue === 'function'
                ? ui.defaultParameterValue(parameter)
                : (parameter && (parameter.parameterType === 2 ||
                    (parameter.parameterType === 6 && parameter.allowMultiple))
                    ? []
                    : parameter && parameter.parameterType === 4 ? false : '');
            this.$set(node.config.parameters, parameter.name, value);
        },
        formatFileSize(value) {
            const bytes = Number(value || 0);
            if (bytes < 1024) return `${bytes} B`;
            if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
            if (bytes < 1024 * 1024 * 1024) return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
            return `${(bytes / 1024 / 1024 / 1024).toFixed(1)} GB`;
        },
        async uploadFunctionFiles(fileList, maxFiles) {
            const files = Array.from(fileList || []);
            if (!files.length) return [];
            if (maxFiles && files.length > Number(maxFiles)) {
                throw new Error(ncfWorkflowText('Frontend.NeuCharWorkflow.SelectAtMostValueFilesAtATime').replace('{0}', maxFiles));
            }
            const form = new FormData();
            files.forEach(file => form.append('files', file, file.name));
            const response = await service.post(
                '/api/Senparc.Areas.Admin/FunctionFiles/upload',
                form,
                { customAlert: true });
            const uploaded = response && response.data && response.data.files;
            if (!Array.isArray(uploaded) || uploaded.length !== files.length) {
                throw new Error(ncfWorkflowText('Frontend.NeuCharWorkflow.TheFileUploadResponseIsInvalid'));
            }
            return uploaded;
        },
        async handleWorkflowFileSelection(event, node, parameter) {
            const selectedFiles = event && event.target ? event.target.files : [];
            if (!selectedFiles.length || !node || !parameter || this.editingLocked) return;
            this.loading = true;
            try {
                const uploaded = await this.uploadFunctionFiles(selectedFiles, parameter.maxFiles);
                const references = parameter.allowMultiple ? uploaded : uploaded.slice(0, 1);
                this.$set(node.config.parameters, parameter.name,
                    parameter.allowMultiple
                        ? references.map(file => file.fileId)
                        : (references[0] ? references[0].fileId : ''));
                if (!this.workflowFileSelections[node.id]) {
                    this.$set(this.workflowFileSelections, node.id, {});
                }
                this.$set(this.workflowFileSelections[node.id], parameter.name, references);
                this.scheduleAutoSave();
            } catch (error) {
                this.$notify({
                    title: ncfWorkflowText('Frontend.NeuCharWorkflow.FileUploadFailed'),
                    message: error && error.message ? error.message : ncfWorkflowText('Frontend.NeuCharWorkflow.FileUploadFailed'),
                    type: 'error'
                });
            } finally {
                this.loading = false;
                if (event && event.target) event.target.value = '';
            }
        },
        expectedShape(parameter) {
            const systemType = String(parameter.systemType || '').toLowerCase();
            const isArray = parameter.parameterType === 2 || systemType.includes('[]') || systemType.includes('list') || systemType.includes('collection');
            const typeName = systemType.includes('bool') ? 'boolean'
                : (systemType.includes('date') || systemType.includes('time')) ? 'datetime'
                : /int|decimal|double|single|float|number/.test(systemType) ? 'number'
                : /string|char|guid/.test(systemType) ? 'string' : 'any';
            return { typeName, isArray };
        },
        bindingCompatibility(node, parameter) {
            const value = node && node.config?.parameters?.[parameter.name];
            const formulaCompatibility = this.formulaParameterCompatibility(parameter, value);
            if (formulaCompatibility && ['danger', 'warning'].includes(formulaCompatibility.level)) return formulaCompatibility;
            if (this.isTemplateValue(value)) {
                if (!this.canUseTemplate(parameter)) return { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.ThisParameterDoesNotSupportEmbeddedVariablesInText') };
                const bindings = this.parameterTemplateBindings(value);
                if (!bindings.length) return formulaCompatibility || { level: 'manual', text: ncfWorkflowText('Frontend.NeuCharWorkflow.ManualInput') };
                const invalid = bindings.find(item => {
                    const source = this.form.graph.nodes.find(node => node.id === item?.source?.nodeId);
                    const field = source && this.nodeOutputFields(source).find(candidate =>
                        candidate.path === (item?.source?.path || '$'));
                    return !source || !this.upstreamNodes(node).some(upstream => upstream.id === source.id) ||
                        !field ||
                        String(item?.source?.sourceKind || 'output') !== String(field.sourceKind || 'output') ||
                        (field.requiresIndex && (item?.source?.collectionIndex === null ||
                            typeof item?.source?.collectionIndex === 'undefined'));
                });
                return invalid
                    ? { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TheVariableSourceInTheTextIsInvalidOrAnUpstreamList') }
                    : formulaCompatibility || { level: 'success', text: ncfWorkflowText('Frontend.NeuCharWorkflow.LinkedValueValue').replace('{0}', bindings.length).replace('{1}', ' upstream values') };
            }
            const rawBinding = this.bindingFor(node, parameter);
            if (!rawBinding) return formulaCompatibility || { level: 'manual', text: ncfWorkflowText('Frontend.NeuCharWorkflow.ManualInput') };
            const source = this.form.graph.nodes.find(item => item.id === rawBinding.nodeId);
            const field = source && this.nodeOutputFields(source).find(item => item.path === (rawBinding.path || '$'));
            if (!source || !this.upstreamNodes(node).some(item => item.id === source.id)) return { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TheReferencedNodeIsNoLongerAValidUpstreamNode') };
            if (!field) return rawBinding.sourceKind === 'function-selection'
                ? { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TheReferencedFunctionSelectionParameterWasRemovedOrIsUnavailableAfterA') }
                : { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TheReferencedOutputFieldNoLongerExists') };
            if (String(rawBinding.sourceKind || 'output') !== String(field.sourceKind || 'output')) {
                return { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TheReferencedFieldTypeChangedAfterAModuleUpdateSelectTheSource') };
            }
            const binding = this.resolvedBindingFor(node, parameter);
            if (!binding) return { level: 'manual', text: ncfWorkflowText('Frontend.NeuCharWorkflow.ManualInput') };
            const expected = this.expectedShape(parameter);
            if (binding.requiresIndex && (binding.collectionIndex === null || typeof binding.collectionIndex === 'undefined')) return { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TheUpstreamValueIsAnObjectListSelectAListIndex') };
            const actualArray = binding.isArray && (binding.itemIndex === null || typeof binding.itemIndex === 'undefined');
            if (expected.isArray !== actualArray) return actualArray
                ? { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TypeMismatchSelectAnArrayIndexBeforePassingASingleValue') }
                : { level: 'danger', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TypeMismatchTheTargetParameterRequiresAnArray') };
            if (!['any', 'object'].includes(expected.typeName) && !['any', 'object'].includes(binding.sourceType) && expected.typeName !== binding.sourceType) return { level: 'warning', text: ncfWorkflowText('Frontend.NeuCharWorkflow.TypeMismatchExpectedValueReceivedValue').replace('{0}', expected.typeName).replace('{1}', binding.sourceType) };
            return { level: 'success', text: ncfWorkflowText('Frontend.NeuCharWorkflow.LinkedValueValue').replace('{0}', binding.sourceType).replace('{1}', actualArray ? '[]' : '') };
        },
        configBindingSelection(node, key) {
            const value = node && node.config[key];
            return this.isBinding(value) ? [value.$source.nodeId, value.$source.path || '$'] : [];
        },
        loopScopeNodeIds(loop) {
            if (!loop || !this.form?.graph) return [];
            const edges = this.form.graph.edges || [];
            const nodes = new Map((this.form.graph.nodes || []).map(node => [node.id, node]));
            const ids = new Set([loop.id]);
            const visited = new Set();
            const queue = edges.filter(edge => edge.source === loop.id).map(edge => edge.target);
            while (queue.length) {
                const currentId = queue.shift();
                if (visited.has(currentId)) continue;
                visited.add(currentId);
                const current = nodes.get(currentId);
                if (!current) continue;
                ids.add(currentId);
                // An explicitly owned loop-end closes this scope. A nested loop-end is
                // transparent to the parent scope so the parent still includes the child.
                if (current.type === 'loop-end' &&
                    (!current.config?.loopId || current.config.loopId === loop.id)) continue;
                edges.filter(edge => edge.source === currentId).forEach(edge => queue.push(edge.target));
            }
            return [...ids];
        },
        loopScopeLabelNodeIds(loop) {
            if (!loop) return [];
            const ids = new Set([loop.id]);
            this.loopBoundaryNodes(loop).forEach(node => ids.add(node.id));
            return [...ids];
        },
        loopsAffectingNode(node) {
            if (!node || !this.form?.graph) return [];
            const loops = this.form.graph.nodes.filter(item => item.type === 'loop');
            return loops.filter(loop => this.loopScopeNodeIds(loop).includes(node.id));
        },
        isLoopScopeHighlighted(node) {
            return !!node && (this.loopHighlight.nodeIds || []).includes(node.id);
        },
        isLoopLabelHighlighted(node) {
            return !!node && (this.loopHighlight.labelNodeIds || []).includes(node.id);
        },
        isLoopScopeEdgeHighlighted(edge) {
            return !!edge && (this.loopHighlight.edgeIds || []).includes(edge.id);
        },
        clearLoopHighlight() {
            if (this.loopHighlightTimer !== null && this.loopHighlightTimer !== undefined && typeof window !== 'undefined') {
                window.clearTimeout(this.loopHighlightTimer);
            }
            this.loopHighlightTimer = null;
            this.loopHighlightSequence += 1;
            this.loopHighlight.nodeIds = [];
            this.loopHighlight.labelNodeIds = [];
            this.loopHighlight.edgeIds = [];
        },
        highlightLoopContext(node) {
            this.clearLoopHighlight();
            const loops = this.loopsAffectingNode(node);
            if (!loops.length) return;

            const nodeIds = new Set();
            const labelNodeIds = new Set();
            const edgeIds = new Set();
            const edges = this.form.graph.edges || [];
            loops.forEach(loop => {
                this.loopScopeNodeIds(loop).forEach(nodeId => nodeIds.add(nodeId));
                this.loopScopeLabelNodeIds(loop).forEach(nodeId => labelNodeIds.add(nodeId));
                const scope = new Set(this.loopScopeNodeIds(loop));
                edges.filter(edge => scope.has(edge.source) && scope.has(edge.target))
                    .forEach(edge => edgeIds.add(edge.id));
            });
            this.loopHighlight.nodeIds = [...nodeIds];
            this.loopHighlight.labelNodeIds = [...labelNodeIds];
            this.loopHighlight.edgeIds = [...edgeIds];

            const sequence = this.loopHighlightSequence;
            if (typeof window !== 'undefined' && typeof window.setTimeout === 'function') {
                this.loopHighlightTimer = window.setTimeout(() => {
                    if (this.loopHighlightSequence === sequence) this.clearLoopHighlight();
                }, 3500);
            }
        },
        loopBoundaryNodes(loop) {
            if (!loop || !this.form?.graph) return [];
            const nodes = this.form.graph.nodes || [];
            const edges = this.form.graph.edges || [];
            const byId = new Map(nodes.map(node => [node.id, node]));
            const queue = edges.filter(edge => edge.source === loop.id).map(edge => edge.target);
            const visited = new Set();
            const boundaries = [];
            while (queue.length) {
                const current = queue.shift();
                if (visited.has(current)) continue;
                visited.add(current);
                const node = byId.get(current);
                if (!node) continue;
                if (node.type === 'loop-end') {
                    const owner = String(node.config?.loopId || '');
                    if (!owner || owner === String(loop.id)) {
                        boundaries.push(node);
                        continue;
                    }
                }
                edges.filter(edge => edge.source === current).forEach(edge => queue.push(edge.target));
            }
            return boundaries;
        },
        loopOwnerOptions(loopEnd) {
            if (!loopEnd || !this.form?.graph) return [];
            return (this.form.graph.nodes || []).filter(loop =>
                loop.type === 'loop' && this.loopBoundaryNodes(loop).some(node => node.id === loopEnd.id));
        },
        loopBoundaryValidationError(loop) {
            const graph = this.form?.graph;
            const boundaries = this.loopBoundaryNodes(loop);
            if (!boundaries.length) return '';
            if (boundaries.length > 1) return ncfWorkflowText('Frontend.NeuCharWorkflow.LoopNodeValueCanHaveOnlyOneLoopEndNodeInIts').replace('{0}', loop.name);
            const boundary = boundaries[0];
            const byId = new Map((graph.nodes || []).map(node => [node.id, node]));
            const outgoing = (graph.edges || []).filter(edge => edge.source === loop.id);
            if (outgoing.length !== 1) return ncfWorkflowText('Frontend.NeuCharWorkflow.LoopNodeValueMustConnectToOneLoopBodyEntry').replace('{0}', loop.name);
            const walk = (currentId, visited) => {
                if (currentId === boundary.id) return '';
                if (visited.has(currentId)) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheLoopBodyPathOfLoopNodeValueIsInvalid').replace('{0}', loop.name);
                visited.add(currentId);
                const current = byId.get(currentId);
                if (!current) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheLoopBodyReferencesAMissingNode');
                if (current.type === 'end' || ['parallel', 'aggregate', 'merge'].includes(current.type)) {
                    return ncfWorkflowText('Frontend.NeuCharWorkflow.TheBodyOfLoopNodeValueDoesNotSupportEndParallelAggregate').replace('{0}', loop.name);
                }
                if (current.type === 'loop-end') {
                    const next = (graph.edges || []).filter(edge => edge.source === currentId);
                    return next.length === 1 ? walk(next[0].target, new Set(visited)) : ncfWorkflowText('Frontend.NeuCharWorkflow.ANestedLoopMustConnectToAFollowingNodeAfterItEnds');
                }
                if (current.type === 'loop') {
                    const nested = this.loopBoundaryNodes(current);
                    if (nested.length !== 1) return ncfWorkflowText('Frontend.NeuCharWorkflow.NestedLoopValueMustExplicitlyConfigureOneUniqueLoopEndNode').replace('{0}', current.name);
                    const next = (graph.edges || []).filter(edge => edge.source === nested[0].id);
                    return next.length === 1 ? walk(next[0].target, new Set(visited)) : ncfWorkflowText('Frontend.NeuCharWorkflow.NestedLoopValueMustConnectToAFollowingNodeAfterItEnds').replace('{0}', current.name);
                }
                const next = (graph.edges || []).filter(edge => edge.source === currentId);
                if (current.type === 'condition') {
                    for (const edge of next) {
                        if (edge.sourceHandle === 'break' && (edge.target !== boundary.id || edge.targetHandle !== 'break')) {
                            return ncfWorkflowText('Frontend.NeuCharWorkflow.TheBreakOutputOfConditionNodeValueMustConnectToTheCurrent').replace('{0}', current.name);
                        }
                        if (edge.sourceHandle !== 'break') {
                            const error = walk(edge.target, new Set(visited));
                            if (error) return error;
                        }
                    }
                    return next.some(edge => edge.sourceHandle === 'true' || edge.sourceHandle === 'false') ? '' : ncfWorkflowText('Frontend.NeuCharWorkflow.ConditionNodeValueInsideTheLoopBodyMustConnectBothTrueAnd').replace('{0}', current.name);
                }
                return next.length === 1 ? walk(next[0].target, visited) : ncfWorkflowText('Frontend.NeuCharWorkflow.TheBodyOfLoopNodeValueMustBeASinglePath').replace('{0}', loop.name);
            };
            return walk(outgoing[0].target, new Set());
        },
        loopCountOutputOptions() {
            return this.upstreamNodes(this.selectedNode).map(node => ({
                value: node.id,
                label: node.name,
                children: this.nodeOutputFields(node)
                    .filter(field => !field.isArray && !field.requiresIndex)
                    .map(field => ({
                        value: field.path,
                        label: `${field.label} · ${ncfWorkflowText('Frontend.NeuCharWorkflow.MustBeAnIntegerFromOneTo100000AtRuntime')}${field.observed ? ' · ' + ncfWorkflowText('Frontend.NeuCharWorkflow.BeforeTheRun') : ''}`
                    }))
            })).filter(option => option.children.length);
        },
        loopCountSourceLabel(node) {
            const binding = node?.config?.count?.$source;
            return binding ? this.templateBindingLabel(binding) : ncfWorkflowText('Frontend.NeuCharWorkflow.InvalidUpstreamSource');
        },
        loopCountFormulaValidationError(node) {
            const value = node?.config?.count;
            if (!this.isTemplateValue(value)) return '';
            const template = this.templateFor(value);
            const text = String(template?.text || '').trim();
            if (!text) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheCountFormulaForLoopNodeValueCannotBeEmpty').replace('{0}', node.name);
            if (!text.includes('{{=') && !(Array.isArray(template?.bindings) && template.bindings.length)) {
                return ncfWorkflowText('Frontend.NeuCharWorkflow.TheCountFormulaForLoopNodeValueMustBeANumericFormula').replace('{0}', node.name);
            }
            return '';
        },
        setLoopCountBinding(node, selection) {
            if (!selection || selection.length < 2) {
                this.$set(node.config, 'count', 3);
                return;
            }
            this.setConfigBinding(node, 'count', selection);
        },
        resetLoopCountManual(node) {
            if (!node || !node.config) return;
            this.$set(node.config, 'count', 3);
        },
        setConfigBinding(node, key, selection) {
            if (!selection || selection.length < 2) { this.$set(node.config, key, ''); return; }
            const source = this.form.graph.nodes.find(item => item.id === selection[0]);
            const field = source && this.nodeOutputFields(source).find(item => item.path === selection[1]);
            if (!source || !field) return;
            this.$set(node.config, key, {
                $source: {
                    nodeId: source.id,
                    path: field.path,
                    sourceType: field.typeName,
                    isArray: !!field.isArray,
                    requiresIndex: !!field.requiresIndex,
                    sourceKind: field.sourceKind || 'output',
                    sourceParameterName: field.sourceParameterName || null,
                    collectionIndex: null,
                    itemIndex: null
                }
            });
        },
        configValueLabel(value) { return this.isBinding(value) ? `${ncfWorkflowText('Frontend.NeuCharWorkflow.InsertUpstreamValue')}: ${value.$source.nodeId}` : String(value || ''); },
        getDisconnectedNodes() {
            const nodes = this.form.graph.nodes || [];
            const nodeIds = new Set(nodes.map(node => node.id));
            const trigger = nodes.find(node => String(node.type).endsWith('trigger'));
            if (!trigger) return [];
            const visited = new Set(); const queue = [trigger.id];
            while (queue.length) {
                const current = queue.shift();
                if (visited.has(current)) continue;
                visited.add(current);
                this.form.graph.edges
                    .filter(edge => edge.source === current && nodeIds.has(edge.target))
                    .forEach(edge => queue.push(edge.target));
            }
            return nodes.filter(node => !visited.has(node.id));
        },
        validate(options) {
            const requireRunnable = !options || options.requireRunnable !== false;
            if (!this.form.name.trim()) return ncfWorkflowText('Frontend.NeuCharWorkflow.EnterAWorkflowName');
            const variables = this.form.graph?.variables || [];
            if (variables.length > 30) return ncfWorkflowText('Frontend.NeuCharWorkflow.AWorkflowCanHaveAtMost30Variables');
            const variableNames = new Set();
            for (const variable of variables) {
                const name = String(variable?.name || '').trim();
                if (!/^[A-Za-z_][A-Za-z0-9_]{0,63}$/.test(name) || /^(input|vars)$/i.test(name)) {
                    return ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowVariableNamesMustBeUniqueStartWithALetterOrUnderscore');
                }
                const key = name.toLowerCase();
                if (variableNames.has(key)) return ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowVariableValueIsDuplicated').replace('{0}', name);
                variableNames.add(key);
                if (this.runtimeTextLength(variable?.value) > 8000) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheValueOfWorkflowVariableValueCannotExceed8000Characters').replace('{0}', name);
            }
            const triggers = this.form.graph.nodes.filter(node => String(node.type).endsWith('trigger'));
            if (triggers.length !== 1) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheWorkflowMustContainExactlyOneTrigger');
            const trigger = triggers[0];
            if (!['manual-trigger', 'interval-trigger', 'webhook-trigger', 'chat-trigger'].includes(trigger.type)) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheTriggerNodeTypeIsInvalid');
            if (this.form.triggerType === 'webhook') {
                if (!['any', 'get', 'post'].includes(String(this.form.webhookMethod || '').toLowerCase())) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheWebhookRequestMethodIsInvalid');
                const names = new Set();
                for (const parameter of this.form.webhookParameters || []) {
                    const name = String(parameter.name || '').trim();
                    if (!/^[A-Za-z_][A-Za-z0-9_.-]{0,63}$/.test(name)) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheWebhookParameterNameFormatIsInvalid');
                    const key = name.toLowerCase();
                    if (names.has(key)) return ncfWorkflowText('Frontend.NeuCharWorkflow.WebhookParameterValueIsDuplicated').replace('{0}', name);
                    names.add(key);
                    if (String(parameter.description || '').length > 500) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheDescriptionOfWebhookParameterValueCannotExceed500Characters').replace('{0}', name);
                }
            }
            if (this.form.triggerType === 'chat') {
                if (String(this.form.chatTitle || '').length > 100) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheChatTitleCannotExceed100Characters');
                if (String(this.form.chatGreeting || '').length > 500) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheChatGreetingCannotExceed500Characters');
            }
            const disconnected = this.getDisconnectedNodes();
            if (requireRunnable && disconnected.length) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheCanvasStillContainsNodesThatAreNotConnectedToTheTrigger');
            for (const node of this.form.graph.nodes) {
                const incoming = this.incomingEdges(node.id);
                if (!this.supportsMultipleInputs(node) && incoming.length > 1) return ncfWorkflowText('Frontend.NeuCharWorkflow.NodeValueAcceptsOnlyOneUpstreamInputUseFunctionAggregateOrMerge').replace('{0}', node.name);
            }
            if (!requireRunnable) return '';
            for (const node of this.form.graph.nodes.filter(item => item.type === 'aggregate')) {
                if (!this.formulaValueText(node.config?.outputTemplate).trim()) return ncfWorkflowText('Frontend.NeuCharWorkflow.AggregateNodeValueMustDefineOutputContent').replace('{0}', node.name);
                if (this.runtimeTextLength(node.config.outputTemplate) > 8000) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheOutputContentOfAggregateNodeValueCannotExceed8000Characters').replace('{0}', node.name);
            }
            for (const node of this.form.graph.nodes.filter(item => item.type === 'loop')) {
                const loopFormulaError = typeof this.loopCountFormulaValidationError === 'function'
                    ? this.loopCountFormulaValidationError(node)
                    : '';
                if (loopFormulaError) return loopFormulaError;
                if (this.isBinding(node.config?.count)) {
                    const loopBoundaryError = this.loopBoundaryValidationError(node);
                    if (loopBoundaryError) return loopBoundaryError;
                    continue;
                }
                if (this.isTemplateValue(node.config?.count)) {
                    const loopBoundaryError = this.loopBoundaryValidationError(node);
                    if (loopBoundaryError) return loopBoundaryError;
                    continue;
                }
                const count = Number(node.config?.count);
                if (!Number.isInteger(count) || count < 1 || count > MaxWorkflowLoopIterations) {
                    return ncfWorkflowText('Frontend.NeuCharWorkflow.TheCountOfLoopNodeValueMustBeAnIntegerFromOne').replace('{0}', node.name).replace('{1}', MaxWorkflowLoopIterations);
                }
                const loopBoundaryError = this.loopBoundaryValidationError(node);
                if (loopBoundaryError) return loopBoundaryError;
            }
            for (const node of this.form.graph.nodes.filter(item => item.type === 'code')) {
                const assignments = Array.isArray(node.config?.assignments) ? node.config.assignments : [];
                if (!assignments.length || assignments.length > 30) return ncfWorkflowText('Frontend.NeuCharWorkflow.SafeCodeNodeValueMustDefineOneTo30VariableAssignments').replace('{0}', node.name);
                for (const assignment of assignments) {
                    if (!variableNames.has(String(assignment?.name || '').trim().toLowerCase())) {
                        return ncfWorkflowText('Frontend.NeuCharWorkflow.SafeCodeNodeValueMayAssignOnlyDeclaredWorkflowVariables').replace('{0}', node.name);
                    }
                    if (this.runtimeTextLength(assignment?.value) > 8000) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheAssignmentInSafeCodeNodeValueCannotExceed8000Characters').replace('{0}', node.name);
                }
            }
            for (const node of this.form.graph.nodes.filter(item => item.type === 'sub-workflow')) {
                const targetId = Number(node.config?.workflowId || 0);
                const target = (this.workflows || []).find(item => Number(item.id) === targetId);
                if (!targetId || !target) return ncfWorkflowText('Frontend.NeuCharWorkflow.SubWorkflowNodeValueMustSelectASavedTargetWorkflow').replace('{0}', node.name);
                if (!target.enabled) return ncfWorkflowText('Frontend.NeuCharWorkflow.TheTargetWorkflowOfSubWorkflowNodeValueIsNotEnabled').replace('{0}', node.name);
                if (targetId === Number(this.form.id || 0)) return ncfWorkflowText('Frontend.NeuCharWorkflow.SubWorkflowNodeValueCannotCallTheCurrentWorkflow').replace('{0}', node.name);
            }
            for (const node of this.form.graph.nodes.filter(item => item.type === 'function')) {
                const fn = this.findFunction(node.config);
                if (!fn || !fn.moduleAvailable) return ncfWorkflowText('Frontend.NeuCharWorkflow.NodeValueReferencesADisabledModuleOrARemovedFunction').replace('{0}', node.name);
                const missing = NeuCharWorkflowUi.firstMissingRequired(fn, node.config.parameters || {});
                if (missing) return ncfWorkflowText('Frontend.NeuCharWorkflow.NodeValueIsMissingRequiredParameterValue').replace('{0}', node.name).replace('{1}', missing.title || missing.name);
                for (const parameter of this.functionParameters(fn)) {
                    if (parameter.hasSyntheticName || parameter.metadataError) {
                        return ncfWorkflowText('Frontend.NeuCharWorkflow.ParameterValueOfNodeValueIsMissingItsOriginalFieldNameOnly').replace('{0}', node.name).replace('{1}', this.parameterDisplayName(parameter));
                    }
                    const compatibility = this.bindingCompatibility(node, parameter);
                    if (compatibility.level === 'danger' || compatibility.level === 'warning') return ncfWorkflowText('Frontend.NeuCharWorkflow.NodeValueParameterValueValue').replace('{0}', node.name).replace('{1}', parameter.title || parameter.name).replace('{2}', compatibility.text);
                }
            }
            for (const node of this.form.graph.nodes.filter(item => ['agent', 'agent-group', 'a2a'].includes(item.type))) {
                const object = this.workflowObjects.find(item => item.providerId === node.config.providerId && item.objectId === node.config.objectId);
                if (!object || !object.enabled) return ncfWorkflowText('Frontend.NeuCharWorkflow.NodeValueReferencesAnUnavailableAgentOrATwoAConnection').replace('{0}', node.name);
            }
            return '';
        },
        addWorkflowVariable() {
            if (this.editingLocked || this.form.graph.variables.length >= 30) return;
            this.form.graph.variables.push({ name: '', value: '' });
        },
        removeWorkflowVariable(index) {
            if (this.editingLocked) return;
            this.form.graph.variables.splice(index, 1);
        },
        addCodeAssignment(node) {
            if (this.editingLocked || !node) return;
            node.config = node.config || {};
            node.config.assignments = Array.isArray(node.config.assignments) ? node.config.assignments : [];
            if (node.config.assignments.length < 30) node.config.assignments.push({ name: '', value: '' });
        },
        setCodeAssignmentValue(assignment, value) {
            if (!assignment) return;
            this.$set(assignment, 'value', value == null ? '' : value);
        },
        removeCodeAssignment(node, index) {
            if (this.editingLocked || !Array.isArray(node?.config?.assignments)) return;
            node.config.assignments.splice(index, 1);
        },
        addWebhookParameter() {
            if (this.editingLocked || this.form.webhookParameters.length >= 50) return;
            this.form.webhookParameters.push({ _id: this.makeId('webhook-parameter'), name: '', required: false, description: '' });
        },
        removeWebhookParameter(index) {
            if (this.editingLocked) return;
            this.form.webhookParameters.splice(index, 1);
        },
        buildTriggerConfig() {
            if (this.form.triggerType === 'interval') {
                if (this.form.scheduleMode === 'daily') {
                    const match = String(this.form.dailyTime || '09:00').match(/^([01]\d|2[0-3]):([0-5]\d)$/);
                    return {
                        scheduleMode: 'daily',
                        dailyHour: match ? Number(match[1]) : 9,
                        dailyMinute: match ? Number(match[2]) : 0,
                        timeZone: String(this.form.timeZone || 'UTC').trim() || 'UTC'
                    };
                }
                return { scheduleMode: 'interval', intervalSeconds: Number(this.form.intervalSeconds || 300) };
            }
            if (this.form.triggerType === 'webhook') {
                return {
                    method: String(this.form.webhookMethod || 'any').toLowerCase(),
                    token: String(this.form.webhookToken || ''),
                    parameters: (this.form.webhookParameters || []).map(parameter => ({
                        name: String(parameter.name || '').trim(),
                        required: !!parameter.required,
                        description: String(parameter.description || '').trim()
                    }))
                };
            }
            if (this.form.triggerType === 'chat') {
                return {
                    title: String(this.form.chatTitle || '').trim(),
                    greeting: String(this.form.chatGreeting || '').trim(),
                    allowGuest: !!this.form.chatAllowGuest
                };
            }
            return {};
        },
        async copyText(value, title = 'Webhook') {
            if (!value) return;
            try {
                await navigator.clipboard.writeText(value);
                this.$notify({ title, message: ncfWorkflowText('Frontend.NeuCharWorkflow.CopiedToTheClipboard'), type: 'success' });
            } catch {
                this.$notify({ title, message: ncfWorkflowText('Frontend.NeuCharWorkflow.CopyFailedCopyItManually'), type: 'warning' });
            }
        },
        openChatPage() {
            if (!this.chatUrl) return;
            window.open(this.chatUrl, '_blank', 'noopener');
        },
        setAutoSaveEnabled(enabled) {
            this.form.autoSaveMinutes = enabled
                ? Math.max(1, Math.round(Number(this.form.autoSaveMinutes || 3)))
                : 0;
        },
        normalizedAutoSaveMinutes() {
            const value = Number(this.form.autoSaveMinutes);
            if (!Number.isFinite(value) || value <= 0) return 0;
            return Math.min(1440, Math.max(1, Math.round(value)));
        },
        resetSaveState() {
            this.clearAutoSaveTimer();
            this.saveState.saving = false;
            this.saveState.lastSavedSignature = '';
            this.saveState.lastSavedLabel = '';
            this.saveState.lastDraftSignature = '';
            this.saveState.lastDraftLabel = '';
            this.saveState.status = 'idle';
            this.saveState.error = '';
            this.saveState.autoSaveBlockedSignature = '';
        },
        markSaved() {
            this.saveState.lastSavedSignature = this.currentSaveSignature;
            this.saveState.lastSavedLabel = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
            this.saveState.lastDraftSignature = this.currentSaveSignature;
            this.saveState.lastDraftLabel = '';
            this.saveState.status = 'saved';
            this.saveState.error = '';
            this.saveState.autoSaveBlockedSignature = '';
            this.scheduleAutoSave();
        },
        clearAutoSaveTimer() {
            if (this.saveState.timer) window.clearTimeout(this.saveState.timer);
            this.saveState.timer = null;
        },
        scheduleAutoSave() {
            this.clearAutoSaveTimer();
            const minutes = this.normalizedAutoSaveMinutes();
            const signature = this.currentSaveSignature;
            if (this.saveState.autoSaveBlockedSignature && this.saveState.autoSaveBlockedSignature !== signature) {
                this.saveState.autoSaveBlockedSignature = '';
            }
            if (this.saveState.autoSaveBlockedSignature === signature) return;
            if (!this.editing || (!this.form.id && !this.draftLoaded) || minutes <= 0) return;
            this.saveState.timer = window.setTimeout(this.runAutoSave, minutes * 60 * 1000);
        },
        async runAutoSave() {
            this.saveState.timer = null;
            if (!this.editingLocked && this.saveDirty && !this.saveState.saving) {
                await this.saveWorkflow({ silent: true, automatic: true, source: 'auto' });
            }
            this.scheduleAutoSave();
        },
        onSaveShortcut(event) {
            if (!this.editing || !(event.metaKey || event.ctrlKey) || String(event.key).toLowerCase() !== 's') return;
            event.preventDefault();
            if (!this.editingLocked) this.saveWorkflow({ source: 'shortcut' });
        },
        async confirmDiscardChanges(action) {
            if (!this.saveDirty) return true;
            if (this.discardConfirming) return false;
            this.discardConfirming = true;
            try {
                await this.$confirm(
                    ncfWorkflowText('Frontend.NeuCharWorkflow.ThisWorkflowHasUnsavedChangesLeavingWillDiscardThem'),
                    action || ncfWorkflowText('Frontend.NeuCharWorkflow.LeaveTheCurrentWorkflow'),
                    {
                        confirmButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.DiscardChanges'),
                        cancelButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.ContinueEditing'),
                        type: 'warning',
                        distinguishCancelAndClose: true
                    });
                return true;
            } catch {
                return false;
            } finally {
                this.discardConfirming = false;
            }
        },
        onBeforeUnload(event) {
            if (!this.saveDirty) return undefined;
            event.preventDefault();
            event.returnValue = '';
            return '';
        },
        applySavedWorkflow(saved) {
            this.draftLoaded = false;
            this.form.id = Number(saved.id || this.form.id || 0);
            this.form.revision = Number(saved.revision || this.form.revision || 0);
            window.NCF_ADMIN_FOOTER_AI_INITIAL_MESSAGE =
                `/edit-workflow --id=${this.form.id} --revision=${this.form.revision} `;
            this.form.autoSaveMinutes = Number(saved.autoSaveMinutes ?? this.form.autoSaveMinutes ?? 3);
            if (typeof saved.enabled === 'boolean') this.form.enabled = saved.enabled;
            if (saved.triggerType) this.form.triggerType = saved.triggerType;
            const trigger = NeuCharWorkflowUi.parseJson(saved.triggerConfigJson, {});
            this.form.scheduleMode = trigger.scheduleMode === 'daily' ? 'daily' : 'interval';
            this.form.intervalSeconds = Number(trigger.intervalSeconds || this.form.intervalSeconds || 300);
            this.form.dailyTime = this.dailyTimeFromTrigger(trigger);
            this.form.timeZone = String(trigger.timeZone || this.form.timeZone || Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC');
            this.form.webhookMethod = String(trigger.method || this.form.webhookMethod || 'any').toLowerCase();
            this.form.webhookToken = String(trigger.token || this.form.webhookToken || '');
            this.form.webhookParameters = (trigger.parameters || this.form.webhookParameters || []).map(parameter => ({
                _id: parameter._id || this.makeId('webhook-parameter'),
                name: parameter.name || '',
                required: !!parameter.required,
                description: parameter.description || ''
            }));
            this.form.chatTitle = String(trigger.title ?? this.form.chatTitle ?? '');
            this.form.chatGreeting = String(trigger.greeting ?? this.form.chatGreeting ?? '');
            if (typeof trigger.allowGuest === 'boolean') this.form.chatAllowGuest = trigger.allowGuest;
            if (saved.runningCount !== undefined && saved.runningCount !== null) {
                this.form.runningCount = Math.max(0, Number(saved.runningCount) || 0);
            }
            if (saved.graphJson) {
                const graph = NeuCharWorkflowUi.parseJson(saved.graphJson, this.form.graph);
                graph.nodes = graph.nodes || [];
                graph.edges = graph.edges || [];
                this.ensureGraphLayout(graph);
                this.form.graph = graph;
            }
            this.markSaved();
            this.syncWorkflowRoute(this.form.id);
            this.updateWorkflowPageTitle();
        },
        applyImportedDraft(draft) {
            const graph = NeuCharWorkflowUi.parseJson(draft.graphJson, { nodes: [], edges: [] });
            graph.nodes = graph.nodes || [];
            graph.edges = graph.edges || [];
            this.ensureGraphLayout(graph);
            const trigger = NeuCharWorkflowUi.parseJson(draft.triggerConfigJson, {});
            this.form = {
                ...this.emptyForm(),
                name: String(draft.name || ''),
                description: String(draft.description || ''),
                triggerType: String(draft.triggerType || 'manual'),
                scheduleMode: trigger.scheduleMode === 'daily' ? 'daily' : 'interval',
                intervalSeconds: Number(trigger.intervalSeconds || 300),
                dailyTime: this.dailyTimeFromTrigger(trigger),
                timeZone: String(trigger.timeZone || Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'),
                webhookMethod: String(trigger.method || 'any').toLowerCase(),
                webhookToken: String(trigger.token || ''),
                webhookParameters: (trigger.parameters || []).map(parameter => ({
                    _id: this.makeId('webhook-parameter'),
                    name: parameter.name || '',
                    required: !!parameter.required,
                    description: parameter.description || ''
                })),
                chatTitle: String(trigger.title || ''),
                chatGreeting: String(trigger.greeting || ''),
                chatAllowGuest: trigger.allowGuest !== false,
                autoSaveMinutes: Number(draft.autoSaveMinutes ?? 3),
                revision: Number(draft.baseWorkflowRevision || 0),
                graph
            };
            this.draftLoaded = true;
            this.editing = true;
            this.resetSaveState();
            this.saveState.lastDraftSignature = this.currentSaveSignature;
            this.saveState.lastDraftLabel = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
            this.saveState.status = 'draft-saved';
            this.scheduleAutoSave();
            this.setSelectedNodes(graph.nodes.length ? [graph.nodes[0]] : [], { openInspector: false });
            this.syncWorkflowRoute();
            this.updateWorkflowPageTitle();
            this.$nextTick(() => this.autoLayout());
        },
        syncWorkflowRoute(workflowId, runId) {
            const url = new URL(window.location.href);
            if (Number(workflowId) > 0) url.searchParams.set('workflowId', String(workflowId));
            else url.searchParams.delete('workflowId');
            if (runId) url.searchParams.set('runId', String(runId));
            else url.searchParams.delete('runId');
            window.history.replaceState(window.history.state, '', url.pathname + url.search + url.hash);
        },
        updateWorkflowPageTitle() {
            const workflowName = String(this.form && this.form.name || '').trim();
            const pageName = ncfWorkflowText('Frontend.NeuCharWorkflow.Workflow');
            NeuCharWorkflowUi.setPageTitle(workflowName ? `${pageName} · ${workflowName}` : pageName);
        },
        async saveWorkflow(options) {
            options = options || {};
            if (this.editingLocked || this.saveState.saving) return null;
            const saveSignature = this.currentSaveSignature;
            if (this.form.id && !this.saveDirty) {
                if (!options.silent) this.$notify({ title: 'Workflow', message: ncfWorkflowText('Frontend.NeuCharWorkflow.ThereAreNoChangesToSave'), type: 'info' });
                this.scheduleAutoSave();
                return { id: this.form.id, revision: this.form.revision, unchanged: true };
            }
            const error = this.validate({ requireRunnable: false });
            if (error) {
                const issue = this.showValidationIssue(error, ncfWorkflowText('Frontend.NeuCharWorkflow.CheckTheNodeConfiguration'), {
                    source: 'save',
                    focus: !options.automatic
                });
                this.saveState.status = 'error';
                this.saveState.error = issue.message;
                if (!options.automatic) this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToSave'), message: issue.message, type: 'warning' });
                return null;
            }
            this.saveState.saving = true;
            this.saveState.status = 'saving';
            this.saveState.error = '';
            try {
                this.syncTriggerNode();
                const isAutomaticDraft = !!options.automatic;
                const isProposal = !isAutomaticDraft;
                const handler = isAutomaticDraft
                    ? 'SaveDraft'
                    : 'Propose';
                const response = await service.post(
                    `/Admin/NeuCharWorkflow/Index?handler=${handler}`,
                    {
                    id: this.form.id || 0,
                    name: this.form.name,
                    description: this.form.description,
                    graphJson: JSON.stringify(this.form.graph),
                    enabled: !!this.form.enabled,
                    triggerType: this.form.triggerType,
                    triggerConfigJson: JSON.stringify(this.buildTriggerConfig()),
                    autoSaveMinutes: this.normalizedAutoSaveMinutes(),
                    expectedRevision: this.form.id ? Number(this.form.revision || 0) : null,
                    saveSource: options.source || 'manual'
                    },
                    { customAlert: true });
                const saved = NeuCharWorkflowUi.unwrap(response);
                if (isAutomaticDraft) {
                    this.saveState.lastDraftSignature = saveSignature;
                    this.saveState.lastDraftLabel = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
                    this.saveState.status = 'draft-saved';
                    this.saveState.error = '';
                    this.scheduleAutoSave();
                    return saved;
                }
                if (isProposal) {
                    this.saveState.lastDraftSignature = saveSignature;
                    this.saveState.lastDraftLabel = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
                    this.saveState.autoSaveBlockedSignature = saveSignature;
                    this.saveState.status = 'awaiting-approval';
                    this.saveState.error = '';
                    this.clearValidationIssue();
                    if (!options.silent) {
                        this.$notify({
                            title: 'Workflow',
                            message: ncfWorkflowText('Frontend.NeuCharWorkflow.ProposalAwaitingApproval'),
                            type: 'success'
                        });
                    }
                    return saved;
                }
                this.applySavedWorkflow(saved);
                this.clearValidationIssue();
                if (!options.silent) {
                    const draftCount = this.disconnectedNodes.length;
                    const message = draftCount
                        ? ncfWorkflowText('Frontend.NeuCharWorkflow.DraftSavedValueDisconnectedNodesWillBlockExecutionTheWorkflowWasDisabled').replace('{0}', draftCount)
                        : (options.source === 'shortcut' ? ncfWorkflowText('Frontend.NeuCharWorkflow.SavedWithTheKeyboardShortcut') : ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowSaved'));
                    this.$notify({ title: 'Workflow', message, type: draftCount ? 'warning' : 'success' });
                }
                await this.refreshWorkflowList();
                return saved;
            } catch (error) {
                const issue = this.showValidationIssue(error, ncfWorkflowText('Frontend.NeuCharWorkflow.CheckTheNodeConfiguration'), {
                    source: 'save',
                    focus: !options.automatic
                });
                const message = issue.message;
                this.saveState.status = 'error';
                this.saveState.error = message;
                if (options.automatic && this.currentSaveSignature === saveSignature) {
                    this.saveState.autoSaveBlockedSignature = saveSignature;
                    this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.AutoSavePaused'), message: `${message}。${ncfWorkflowText('Frontend.NeuCharWorkflow.CheckTheNodeConfiguration')}`, type: 'warning' });
                }
                if (!options.automatic) this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.SaveFailed'), message, type: 'error' });
                return null;
            } finally { this.saveState.saving = false; }
        },
        async startWorkflow() {
            if (this.run.running || this.run.validating) return;
            const localError = this.validate({ requireRunnable: true });
            if (localError) {
                const issue = this.showValidationIssue(localError, ncfWorkflowText('Frontend.NeuCharWorkflow.PreRunValidationFailed'), {
                    source: 'run',
                    nodeIds: /\u672a\u8fde\u63a5\u5230\u89e6\u53d1\u5668/.test(localError) ? this.getDisconnectedNodes().map(node => node.id) : undefined
                });
                this.appendConsole('validation', issue.message, 'failed');
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.PreRunValidationFailed'), message: issue.message, type: 'warning' });
                return;
            }
            this.clearValidationIssue();
            this.run.validating = true;
            this.run.error = '';
            this.run.finalOutput = '';
            this.run.events = [];
            this.run.nodeStates = {};
            this.run.humanInteractions = [];
            this.run.humanReplyVisible = false;
            this.run.humanReplyRequest = null;
            this.run.humanReplyInput = '';
            this.appendConsole('validation', ncfWorkflowText('Frontend.NeuCharWorkflow.SavingAndValidatingTheCurrentWorkflow'), 'running');
            try {
                const saved = await this.saveWorkflow({ silent: true });
                if (!saved) return;
                await service.post('/Admin/NeuCharWorkflow/Index?handler=ValidateRun', { id: this.form.id, input: this.run.input }, { customAlert: true });
                this.appendConsole('validation', ncfWorkflowText('Frontend.NeuCharWorkflow.ParameterReferenceAndTypeValidationPassed'), 'success');
                const response = await service.post('/Admin/NeuCharWorkflow/Index?handler=StartRun', { id: this.form.id, input: this.run.input }, { customAlert: true });
                const data = NeuCharWorkflowUi.unwrap(response) || {};
                this.run.runId = data.runId;
                this.run.running = true;
                this.run.status = 'running';
                this.run.lastSequence = 0;
                this.pollRun();
            } catch (error) {
                const issue = this.showValidationIssue(error, ncfWorkflowText('Frontend.NeuCharWorkflow.PreRunValidationFailed'), { source: 'run' });
                const message = issue.message;
                this.run.status = 'failed'; this.run.error = message;
                this.appendConsole('validation', message, 'failed');
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToRun'), message, type: 'error' });
            } finally { this.run.validating = false; }
        },
        async pollRun() {
            if (!this.run.runId) return;
            try {
                const response = await service.get(`/Admin/NeuCharWorkflow/Index?handler=RunStatus&runId=${encodeURIComponent(this.run.runId)}&afterSequence=${this.run.lastSequence}`);
                const snapshot = NeuCharWorkflowUi.unwrap(response) || {};
                if (snapshot.runningCount !== undefined && snapshot.runningCount !== null) {
                    this.form.runningCount = Math.max(0, Number(snapshot.runningCount) || 0);
                }
                (snapshot.events || []).forEach(event => {
                    this.run.lastSequence = Math.max(this.run.lastSequence, Number(event.sequence || 0));
                    this.applyRunEvent(event);
                });
                this.run.humanInteractions = Array.isArray(snapshot.humanInteractions)
                    ? snapshot.humanInteractions
                    : [];
                this.syncHumanInteractionDialog();
                if (snapshot.running) {
                    this.run.pollTimer = window.setTimeout(this.pollRun, 450);
                    return;
                }
                this.run.running = false;
                this.run.aborting = false;
                this.run.status = snapshot.succeeded ? 'success' : 'failed';
                this.syncWorkflowRoute(this.form.id);
                this.run.finalOutput = snapshot.finalOutput || '';
                this.run.error = snapshot.errorMessage || '';
                this.appendConsole('workflow', snapshot.succeeded ? ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowRunCompleted') : (snapshot.errorMessage || ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowRunFailed')), snapshot.succeeded ? 'success' : 'failed', snapshot.finalOutput);
            } catch (error) {
                this.run.running = false; this.run.aborting = false; this.run.status = 'failed';
                this.run.error = this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.FailedToReadRunStatus'));
                this.syncWorkflowRoute(this.form.id);
                this.appendConsole('workflow', this.run.error, 'failed');
            }
        },
        syncHumanInteractionDialog() {
            const pending = this.run.humanInteractions || [];
            const currentId = this.run.humanReplyRequest && this.run.humanReplyRequest.requestId;
            if (currentId && !pending.some(item => item.requestId === currentId)) {
                this.run.humanReplyVisible = false;
                this.run.humanReplyRequest = null;
                this.run.humanReplyInput = '';
            }
            if (!this.run.humanReplyRequest && pending.length) {
                this.openHumanInteraction(pending[0]);
            }
        },
        openHumanInteraction(request) {
            if (!request) return;
            this.run.humanReplyRequest = request;
            this.run.humanReplyInput = this.requiresHumanTextInput(request) ? '' : (request.prompt || '');
            this.run.humanReplyVisible = true;
        },
        requiresHumanTextInput(request) {
            return ['humanTurn', 'workflowInput'].includes(String(request?.requestType || ''));
        },
        async resolveHumanInteraction(approved) {
            const request = this.run.humanReplyRequest;
            if (!request || this.run.humanReplySubmitting || !this.run.runId) return;
            const requiresTextInput = this.requiresHumanTextInput(request);
            if (requiresTextInput && !String(this.run.humanReplyInput || '').trim()) {
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.HumanInputRequired'), message: ncfWorkflowText('Frontend.NeuCharWorkflow.EnterTextBeforeContinuingTheWorkflow'), type: 'warning' });
                return;
            }
            this.run.humanReplySubmitting = true;
            try {
                await service.post('/Admin/NeuCharWorkflow/Index?handler=ResolveHuman', {
                    runId: this.run.runId,
                    requestId: request.requestId,
                    approved: !!approved,
                    input: requiresTextInput ? String(this.run.humanReplyInput || '').trim() : '',
                    reason: requiresTextInput ? ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowQuickInput') : ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowQuickApproval')
                }, { customAlert: true });
                this.run.humanInteractions = this.run.humanInteractions.filter(item => item.requestId !== request.requestId);
                this.run.humanReplyVisible = false;
                this.run.humanReplyRequest = null;
                this.run.humanReplyInput = '';
                this.$notify({ title: 'Workflow', message: approved ? ncfWorkflowText('Frontend.NeuCharWorkflow.HumanResponseSubmittedTheFlowWillContinueWaitingOrExecuting') : ncfWorkflowText('Frontend.NeuCharWorkflow.ThisToolCallWasRejectedTheFlowWillContinueProcessing'), type: approved ? 'success' : 'warning' });
            } catch (error) {
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.HumanHandlingFailed'), message: this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.TheRequestMayHaveBeenHandledThroughAnotherEntryPoint')), type: 'error' });
            } finally {
                this.run.humanReplySubmitting = false;
            }
        },
        closeHumanInteractionDialog() {
            this.run.humanReplyVisible = false;
        },
        async abortWorkflow() {
            if (!this.run.running || this.run.aborting || !this.run.runId) return;
            try {
                if (this.$confirm) {
                    await this.$confirm(ncfWorkflowText('Frontend.NeuCharWorkflow.TheCurrentWorkflowWillStopStartedExternalCallsMayNeedToWait'), ncfWorkflowText('Frontend.NeuCharWorkflow.ConfirmAbortAlternate'), {
                        confirmButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.AbortAlternate'),
                        cancelButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.Continue'),
                        type: 'warning'
                    });
                }
            } catch (_) {
                return;
            }

            this.run.aborting = true;
            try {
                await service.post('/Admin/NeuCharWorkflow/Index?handler=AbortRun', { runId: this.run.runId }, { customAlert: true });
                this.appendConsole('workflow', ncfWorkflowText('Frontend.NeuCharWorkflow.ManualAbortRequestedWaitingForTheCurrentNodeToRespondToCancellation'), 'running');
                this.clearRunPoll();
                this.pollRun();
            } catch (error) {
                const message = this.errorMessage(error, ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowAbortFailed'));
                this.run.aborting = false;
                this.$notify({ title: ncfWorkflowText('Frontend.NeuCharWorkflow.UnableToAbort'), message, type: 'error' });
            }
        },
        applyRunEvent(event) {
            if (event && event.outputSchema) {
                const schema = NeuCharWorkflowUi.parseJson(event.outputSchema, null);
                if (schema && schema.nodeId && Array.isArray(schema.fields)) {
                    const index = this.observedOutputSchemas.findIndex(item => item.nodeId === schema.nodeId);
                    if (index >= 0) this.$set(this.observedOutputSchemas, index, schema);
                    else this.observedOutputSchemas.push(schema);
                }
            }
            if (event.nodeId && ['running', 'success', 'failed'].includes(event.status)) this.$set(this.run.nodeStates, event.nodeId, event.status);
            this.run.events.push(event);
            if (this.run.events.length > MaxWorkflowConsoleEvents) {
                this.run.events.splice(0, this.run.events.length - MaxWorkflowConsoleEvents);
            }
            this.$nextTick(() => { const el = this.$refs.consoleLog; if (el) el.scrollTop = el.scrollHeight; });
        },
        appendConsole(nodeName, message, status, output) {
            this.applyRunEvent({ sequence: 0, nodeId: '', nodeName, message, status, output: output || '', timestamp: new Date().toISOString() });
        },
        clearConsole() { if (!this.run.running) this.run.events = []; },
        clearRunPoll() { if (this.run.pollTimer) window.clearTimeout(this.run.pollTimer); this.run.pollTimer = null; },
        resetRunState() {
            this.clearRunPoll();
            this.run.running = false; this.run.validating = false; this.run.aborting = false; this.run.runId = ''; this.run.status = 'idle';
            this.run.events = []; this.run.lastSequence = 0; this.run.nodeStates = {}; this.run.finalOutput = ''; this.run.error = '';
            this.run.humanInteractions = []; this.run.humanReplyVisible = false; this.run.humanReplyRequest = null;
            this.run.humanReplyInput = ''; this.run.humanReplySubmitting = false;
        },
        errorMessage(error, fallback) {
            return this.validationIssueFromError(error, fallback).message;
        },
        async handleWorkflowAction(action) {
            if (action === 'new') {
                await this.createWorkflow();
                return;
            }
            if (action === 'settings') {
                if (!this.editingLocked) this.workflowSettingsVisible = true;
                return;
            }
            if (action === 'auto-layout') {
                this.autoLayout();
                return;
            }
            if (action === 'align-grid') {
                this.alignToNearbyGrid();
                return;
            }
            if (action === 'fit-canvas') {
                this.fitCanvasToNodes();
                return;
            }
            if (action === 'tasks') {
                if (await this.confirmDiscardChanges(ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowTaskList'))) {
                    NeuCharWorkflowUi.openPage(
                        '/Admin/NeuCharWorkflow/Tasks',
                        ncfWorkflowText('Frontend.NeuCharWorkflow.WorkflowTaskList'));
                }
                return;
            }
            if (action !== 'delete' || !this.form.id || this.editingLocked || this.saveState.saving) return;
            try {
                await this.$confirm(
                    ncfWorkflowText('Frontend.NeuCharWorkflow.DeleteWorkflowValueThisActionCannotBeUndone').replace('{0}', this.form.name || this.form.id),
                    ncfWorkflowText('Frontend.NeuCharWorkflow.DeleteWorkflow'),
                    {
                        confirmButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.Delete'),
                        cancelButtonText: ncfWorkflowText('Frontend.NeuCharWorkflow.Cancel'),
                        type: 'warning'
                    });
            } catch {
                return;
            }
            await this.deleteWorkflow();
        },
        async deleteWorkflow() {
            if (!this.form.id || this.editingLocked || this.saveState.saving) return;
            await service.post('/Admin/NeuCharWorkflow/Index?handler=Delete', { id: this.form.id }, { customAlert: true });
            this.form = this.emptyForm(); this.draftLoaded = false; this.observedOutputSchemas = []; this.editing = false; this.resetSaveState(); this.resetRunState(); await this.refreshWorkflowList();
            this.syncWorkflowRoute();
            this.updateWorkflowPageTitle();
        }
    }
});
