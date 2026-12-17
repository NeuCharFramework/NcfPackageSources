window.ncfShowNeuCharChatMessage = window.ncfShowNeuCharChatMessage || function(vm, type, message) {
  const text = typeof message === 'string' ? message : message && message.message
    ? message.message : String(message || '');
  const messageApi = vm && vm.$message;
  if (messageApi && typeof messageApi[type] === 'function') {
    messageApi[type](text);
    return;
  }
  if (typeof messageApi === 'function') {
    messageApi({ type, message: text });
    return;
  }
  if (typeof ELEMENT !== 'undefined' && ELEMENT && typeof ELEMENT.Message === 'function') {
    ELEMENT.Message({ type, message: text });
    return;
  }
  console.error(text);
};

window.ChatLauncherMixin = {
  data() {
    return {
      moduleStorageKey: 'ncf.admin.chat.selectedModuleUids',
      functionSelectionStorageKey: 'ncf.admin.chat.selectedFunctionKeysByModule',
      workflowStorageKey: 'ncf.admin.chat.selectedWorkflowIds',
      connectorStorageKey: 'ncf.admin.chat.selectedConnectorInstanceIds',
      aiModelStorageKey: 'ncf.admin.chat.sessionAiModelMap',
      modeStorageKey: 'ncf.admin.chat.sessionModeMap',
      chatInputText: '',
      launcherAiModelId: 0,
      launcherChatMode: 'plan',
      launcherUseMemory: false,
      launcherMemoryMode: 0,
      sessionAiModelMap: {},
      sessionModeMap: {},
      selectedModules: [],
      selectedFunctionKeysByModule: {},
      selectedConnectorInstanceIds: [],
      moduleSelectorVisible: false,
      moduleSelectorTab: 'modules',
      moduleSearchKeyword: '',
      workflowSearchKeyword: '',
      connectorSearchKeyword: '',
      activePreviewModuleUid: '',
      activePreviewWorkflowId: 0,
      activePreviewConnectorInstanceId: '',
      availableModules: [],
      selectedModuleUids: [],
      availableWorkflows: [],
      availableConnectors: [],
      availableWorkspaces: [],
      moduleSelectorSessionId: 0,
      savingModuleSelection: false,
      currentSessionWorkspacePopoverVisible: false,
      editingSessionWorkspaceWriteEnabled: false,
      editingSessionWorkspaceCliEnabled: false,
      savingSessionWorkspaceSettings: false,
      selectedWorkspaceId: '',
      workspaceWriteEnabled: false,
      workspaceCliEnabled: false,
      workspaceRuntimeExecutionEnabled: false,
      workspaceRuntimeProvider: '',
      workspaceRuntimeIsolationLevel: '',
      loadingWorkspaceOptions: false,
      createWorkspaceDialogVisible: false,
      createWorkspaceName: '',
      creatingWorkspace: false,
      selectedWorkflowIds: [],
      selectedWorkflows: [],
      loadingModuleOptions: false,
      loadingWorkflowOptions: false,
      loadingConnectorOptions: false,
      isCreatingSession: false
    };
  },
  computed: {
    filteredAvailableModules() {
      const keyword = (this.moduleSearchKeyword || '').trim().toLowerCase();
      if (!keyword) {
        return this.availableModules;
      }

      return this.availableModules.filter((item) => {
        return (
          (item.name || '').toLowerCase().includes(keyword) ||
          (item.description || '').toLowerCase().includes(keyword) ||
          (item.uid || '').toLowerCase().includes(keyword)
        );
      });
    },
    sortedFilteredAvailableModules() {
      const selectedUidSet = new Set(this.selectedModuleUids);
      return this.filteredAvailableModules.slice().sort((a, b) => {
        const aSelected = selectedUidSet.has(a.uid) ? 0 : 1;
        const bSelected = selectedUidSet.has(b.uid) ? 0 : 1;
        if (aSelected !== bSelected) {
          return aSelected - bSelected;
        }

        return (a.name || '').localeCompare(b.name || '', 'zh-Hans-CN');
      });
    },
    previewModule() {
      if (!this.activePreviewModuleUid) {
        return null;
      }

      return this.availableModules.find((item) => item.uid === this.activePreviewModuleUid) || null;
    },
    isAllFilteredSelected() {
      if (this.filteredAvailableModules.length === 0) {
        return false;
      }

      return this.filteredAvailableModules.every((item) => this.selectedModuleUids.includes(item.uid));
    },
    moduleSelectionIndeterminate() {
      if (this.filteredAvailableModules.length === 0) {
        return false;
      }

      const selectedCount = this.filteredAvailableModules.filter((item) => this.selectedModuleUids.includes(item.uid)).length;
      return selectedCount > 0 && selectedCount < this.filteredAvailableModules.length;
    },
    filteredAvailableWorkflows() {
      const keyword = (this.workflowSearchKeyword || '').trim().toLowerCase();
      if (!keyword) {
        return this.availableWorkflows;
      }

      return this.availableWorkflows.filter((item) => {
        return (
          (item.name || '').toLowerCase().includes(keyword) ||
          (item.description || '').toLowerCase().includes(keyword) ||
          (item.parameters || []).some((parameter) =>
            (parameter.name || '').toLowerCase().includes(keyword) ||
            (parameter.description || '').toLowerCase().includes(keyword))
        );
      });
    },
    sortedFilteredAvailableWorkflows() {
      const selectedIdSet = new Set(this.selectedWorkflowIds);
      return this.filteredAvailableWorkflows.slice().sort((a, b) => {
        const aSelected = selectedIdSet.has(a.id) ? 0 : 1;
        const bSelected = selectedIdSet.has(b.id) ? 0 : 1;
        if (aSelected !== bSelected) {
          return aSelected - bSelected;
        }
        return (a.name || '').localeCompare(b.name || '', 'zh-Hans-CN');
      });
    },
    previewWorkflow() {
      if (!this.activePreviewWorkflowId) {
        return null;
      }
      return this.availableWorkflows.find((item) => item.id === this.activePreviewWorkflowId) || null;
    },
    isAllFilteredWorkflowsSelected() {
      if (this.filteredAvailableWorkflows.length === 0) {
        return false;
      }
      return this.filteredAvailableWorkflows.every((item) => this.selectedWorkflowIds.includes(item.id));
    },
    workflowSelectionIndeterminate() {
      if (this.filteredAvailableWorkflows.length === 0) {
        return false;
      }
      const selectedCount = this.filteredAvailableWorkflows
        .filter((item) => this.selectedWorkflowIds.includes(item.id))
        .length;
      return selectedCount > 0 && selectedCount < this.filteredAvailableWorkflows.length;
    },
    filteredAvailableConnectors() {
      const keyword = (this.connectorSearchKeyword || '').trim().toLowerCase();
      if (!keyword) {
        return this.availableConnectors;
      }

      return this.availableConnectors.filter((item) => {
        return (
          (item.name || '').toLowerCase().includes(keyword) ||
          (item.connectorName || '').toLowerCase().includes(keyword) ||
          (item.description || '').toLowerCase().includes(keyword) ||
          (item.actions || []).some(action =>
            (action.name || '').toLowerCase().includes(keyword) ||
            (action.description || '').toLowerCase().includes(keyword))
        );
      });
    },
    sortedFilteredAvailableConnectors() {
      const selectedIds = new Set(this.selectedConnectorInstanceIds);
      return this.filteredAvailableConnectors.slice().sort((a, b) => {
        const aSelected = selectedIds.has(a.instanceId) ? 0 : 1;
        const bSelected = selectedIds.has(b.instanceId) ? 0 : 1;
        if (aSelected !== bSelected) {
          return aSelected - bSelected;
        }
        return (a.name || '').localeCompare(b.name || '', 'zh-Hans-CN');
      });
    },
    previewConnector() {
      if (!this.activePreviewConnectorInstanceId) {
        return null;
      }
      return this.availableConnectors.find(item =>
        item.instanceId === this.activePreviewConnectorInstanceId) || null;
    },
    isAllFilteredConnectorsSelected() {
      if (this.filteredAvailableConnectors.length === 0) {
        return false;
      }
      return this.filteredAvailableConnectors.every(item =>
        this.selectedConnectorInstanceIds.includes(item.instanceId));
    },
    connectorSelectionIndeterminate() {
      const selectedCount = this.filteredAvailableConnectors.filter(item =>
        this.selectedConnectorInstanceIds.includes(item.instanceId)).length;
      return selectedCount > 0 && selectedCount < this.filteredAvailableConnectors.length;
    },
    referenceSelectionCount() {
      return (this.selectedModules || []).length
        + (this.selectedWorkflows || []).length
        + (this.selectedConnectorInstanceIds || []).length;
    },
    selectedWorkspaceLabel() {
      if (!this.selectedWorkspaceId) {
        return '添加 Workspace';
      }

      const workspace = (this.availableWorkspaces || []).find(item => String(item.id) === String(this.selectedWorkspaceId));
      return workspace ? workspace.name : '已选择 Workspace';
    }
  },
  mounted() {
    this.restoreSelectedModuleUids();
    this.restoreSelectedFunctionKeysByModule();
    this.restoreSelectedWorkflowIds();
    this.restoreSelectedConnectorInstanceIds();
    this.restoreSessionAiModelMap();
    this.restoreSessionModeMap();
    this.ensureModuleOptionsLoaded(false);
  },
  watch: {
    selectedModules: {
      deep: true,
      handler(value) {
        const selectedUids = (value || []).map((item) => item.uid);
        this.persistSelectedModuleUids(selectedUids);
      }
    },
    selectedWorkflows: {
      deep: true,
      handler(value) {
        this.persistSelectedWorkflowIds((value || []).map((item) => item.id));
      }
    },
    sortedFilteredAvailableModules: {
      deep: true,
      handler() {
        this.ensurePreviewModule();
      }
    },
    sortedFilteredAvailableWorkflows: {
      deep: true,
      handler() {
        this.ensurePreviewWorkflow();
      }
    },
    sortedFilteredAvailableConnectors: {
      deep: true,
      handler() {
        this.ensurePreviewConnector();
      }
    }
  },
  methods: {
    persistSelectedModuleUids(uids) {
      try {
        localStorage.setItem(this.moduleStorageKey, JSON.stringify(uids || []));
      } catch (error) {
        console.warn('保存已选模块失败:', error);
      }
    },

    restoreSelectedModuleUids() {
      try {
        const raw = localStorage.getItem(this.moduleStorageKey);
        if (!raw) {
          return;
        }

        const uids = JSON.parse(raw);
        if (!Array.isArray(uids)) {
          return;
        }

        this.selectedModuleUids = uids.filter((uid) => typeof uid === 'string' && uid.length > 0);
      } catch (error) {
        console.warn('读取已选模块失败:', error);
      }
    },

    persistSelectedFunctionKeysByModule() {
      try {
        localStorage.setItem(
          this.functionSelectionStorageKey,
          JSON.stringify(this.selectedFunctionKeysByModule || {}));
      } catch (error) {
        console.warn('保存已选 Function 失败:', error);
      }
    },

    restoreSelectedFunctionKeysByModule() {
      try {
        const raw = localStorage.getItem(this.functionSelectionStorageKey);
        if (!raw) {
          return;
        }

        const selections = JSON.parse(raw);
        if (!selections || typeof selections !== 'object' || Array.isArray(selections)) {
          return;
        }

        this.selectedFunctionKeysByModule = Object.keys(selections).reduce((result, uid) => {
          if (Array.isArray(selections[uid])) {
            result[uid] = Array.from(new Set(
              selections[uid].filter(key => typeof key === 'string' && key.length > 0)));
          }
          return result;
        }, {});
      } catch (error) {
        console.warn('读取已选 Function 失败:', error);
      }
    },

    persistSelectedConnectorInstanceIds(ids) {
      try {
        localStorage.setItem(
          this.connectorStorageKey,
          JSON.stringify(ids || []));
      } catch (error) {
        console.warn('保存已选 Connector 失败:', error);
      }
    },

    restoreSelectedConnectorInstanceIds() {
      try {
        const raw = localStorage.getItem(this.connectorStorageKey);
        if (!raw) {
          return;
        }
        const ids = JSON.parse(raw);
        if (!Array.isArray(ids)) {
          return;
        }
        this.selectedConnectorInstanceIds = Array.from(new Set(
          ids.filter(id => typeof id === 'string' && id.length > 0)));
      } catch (error) {
        console.warn('读取已选 Connector 失败:', error);
      }
    },

    persistSelectedWorkflowIds(ids) {
      try {
        localStorage.setItem(this.workflowStorageKey, JSON.stringify(ids || []));
      } catch (error) {
        console.warn('保存已选 Workflow 失败:', error);
      }
    },

    restoreSelectedWorkflowIds() {
      try {
        const raw = localStorage.getItem(this.workflowStorageKey);
        if (!raw) {
          return;
        }
        const ids = JSON.parse(raw);
        if (!Array.isArray(ids)) {
          return;
        }
        this.selectedWorkflowIds = ids
          .map((id) => Number.parseInt(id, 10))
          .filter((id) => Number.isInteger(id) && id > 0);
      } catch (error) {
        console.warn('读取已选 Workflow 失败:', error);
      }
    },

    normalizeAiModelId(value) {
      const parsedValue = Number.parseInt(value, 10);
      return Number.isInteger(parsedValue) && parsedValue > 0 ? parsedValue : 0;
    },

    persistSessionAiModelMap() {
      try {
        localStorage.setItem(this.aiModelStorageKey, JSON.stringify(this.sessionAiModelMap || {}));
      } catch (error) {
        console.warn('保存会话 AI 模型失败:', error);
      }
    },

    restoreSessionAiModelMap() {
      try {
        const raw = localStorage.getItem(this.aiModelStorageKey);
        if (!raw) {
          return;
        }

        const parsed = JSON.parse(raw);
        if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) {
          return;
        }

        this.sessionAiModelMap = Object.keys(parsed).reduce((result, key) => {
          result[key] = this.normalizeAiModelId(parsed[key]);
          return result;
        }, {});
      } catch (error) {
        console.warn('读取会话 AI 模型失败:', error);
      }
    },

    setSessionAiModelId(sessionId, aiModelId) {
      if (!sessionId) {
        return;
      }

      this.$set(this.sessionAiModelMap, String(sessionId), this.normalizeAiModelId(aiModelId));
      this.persistSessionAiModelMap();
    },

    getSessionAiModelId(sessionId) {
      if (!sessionId) {
        return 0;
      }

      return this.normalizeAiModelId(this.sessionAiModelMap[String(sessionId)]);
    },

    persistSessionModeMap() {
      try {
        localStorage.setItem(this.modeStorageKey, JSON.stringify(this.sessionModeMap || {}));
      } catch (error) {
        console.warn('保存会话模式失败:', error);
      }
    },

    restoreSessionModeMap() {
      try {
        const raw = localStorage.getItem(this.modeStorageKey);
        if (!raw) return;
        const parsed = JSON.parse(raw);
        if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return;
        this.sessionModeMap = Object.keys(parsed).reduce((result, key) => {
          result[key] = Number(parsed[key]) === 2 ? 2 : Number(parsed[key]) === 1 ? 1 : 0;
          return result;
        }, {});
      } catch (error) {
        console.warn('读取会话模式失败:', error);
      }
    },

    setSessionMode(sessionId, mode) {
      if (!sessionId) return;
      const value = Number(mode) === 2 ? 2 : Number(mode) === 1 ? 1 : 0;
      this.$set(this.sessionModeMap, String(sessionId), value);
      this.persistSessionModeMap();
    },

    getSessionMode(sessionId) {
      if (!sessionId) return 0;
      const value = this.sessionModeMap[String(sessionId)];
      return Number(value) === 2 ? 2 : Number(value) === 1 ? 1 : 0;
    },

    syncSelectedModulesFromUids() {
      const uidSet = new Set(this.selectedModuleUids);
      this.selectedModules = this.availableModules.filter((item) => uidSet.has(item.uid));
    },

    syncSelectedWorkflowsFromIds() {
      const idSet = new Set(this.selectedWorkflowIds);
      this.selectedWorkflows = this.availableWorkflows.filter((item) => idSet.has(item.id));
    },

    setPreviewModule(uid) {
      this.activePreviewModuleUid = uid;
    },

    ensurePreviewModule() {
      if (this.sortedFilteredAvailableModules.length === 0) {
        this.activePreviewModuleUid = '';
        return;
      }

      const exists = this.sortedFilteredAvailableModules.some((item) => item.uid === this.activePreviewModuleUid);
      if (!exists) {
        this.activePreviewModuleUid = this.sortedFilteredAvailableModules[0].uid;
      }
    },

    setPreviewWorkflow(id) {
      this.activePreviewWorkflowId = id;
    },

    ensurePreviewWorkflow() {
      if (this.sortedFilteredAvailableWorkflows.length === 0) {
        this.activePreviewWorkflowId = 0;
        return;
      }
      const exists = this.sortedFilteredAvailableWorkflows.some((item) => item.id === this.activePreviewWorkflowId);
      if (!exists) {
        this.activePreviewWorkflowId = this.sortedFilteredAvailableWorkflows[0].id;
      }
    },

    setPreviewConnector(instanceId) {
      this.activePreviewConnectorInstanceId = instanceId;
    },

    ensurePreviewConnector() {
      if (this.sortedFilteredAvailableConnectors.length === 0) {
        this.activePreviewConnectorInstanceId = '';
        return;
      }
      const exists = this.sortedFilteredAvailableConnectors.some(item =>
        item.instanceId === this.activePreviewConnectorInstanceId);
      if (!exists) {
        this.activePreviewConnectorInstanceId =
          this.sortedFilteredAvailableConnectors[0].instanceId;
      }
    },

    handleLauncherInputKeydown(event) {
      if (typeof this.handleSlashCommandKeydown === 'function'
        && this.handleSlashCommandKeydown(event, 'chatInputText')) return;
      if (typeof this.handleWorkspaceMentionKeydown === 'function'
        && this.handleWorkspaceMentionKeydown(event, 'chatInputText')) return;
      if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
        event.preventDefault();
        this.startChatSession();
      }
    },

    normalizeModuleItem(item) {
      return {
        uid: item.uid,
        name: item.menuName || item.name || ncfT('NeuCharChat.UnknownModule'),
        icon: item.icon || 'fa fa-cube',
        description: item.description || ncfT('Admin.Home.NoDescription'),
        version: item.version || '',
        menus: item.menus || [],
        functions: (item.functions || [])
          .filter(func => func.aiCallable !== false)
          .map(func => ({
            key: func.key || func.methodName || func.name || '',
            name: func.name || func.methodName || func.key || '',
            description: func.description || ''
          }))
          .filter(func => func.key)
      };
    },

    normalizeWorkflowItem(item) {
      return {
        id: Number.parseInt(item.id, 10),
        name: item.name || `Workflow #${item.id}`,
        description: item.description || '',
        parameters: item.parameters || []
      };
    },

    normalizeConnectorItem(item) {
      return {
        instanceId: item.instanceId || '',
        name: item.name || item.instanceId || ncfT('NeuCharChat.UnknownConnector'),
        connectorName: item.connectorName || '',
        description: item.description || ncfT('NeuCharChat.ConnectorSelection.NoDescription'),
        actions: (item.actions || []).map(action => ({
          key: action.key || '',
          name: action.name || action.key || '',
          description: action.description || ''
        })).filter(action => action.key)
      };
    },

    getModuleFunctionKeys(module) {
      return (module && Array.isArray(module.functions) ? module.functions : [])
        .map(func => func && (func.key || func.methodName || func.name))
        .filter(key => typeof key === 'string' && key.length > 0);
    },

    getSelectedFunctionKeys(module) {
      const allKeys = this.getModuleFunctionKeys(module);
      if (!module || !Object.prototype.hasOwnProperty.call(
        this.selectedFunctionKeysByModule, module.uid)) {
        return allKeys;
      }

      const allowed = new Set(allKeys);
      return (this.selectedFunctionKeysByModule[module.uid] || [])
        .filter(key => allowed.has(key));
    },

    getModuleFunctionKeysForRequest(module) {
      const allKeys = this.getModuleFunctionKeys(module);
      if (allKeys.length === 0) {
        return null;
      }

      const selectedKeys = this.getSelectedFunctionKeys(module);
      return selectedKeys.length === allKeys.length ? null : selectedKeys.slice();
    },

    isAllFunctionsSelected(module) {
      const allKeys = this.getModuleFunctionKeys(module);
      return allKeys.length > 0 && this.getSelectedFunctionKeys(module).length === allKeys.length;
    },

    functionSelectionIndeterminate(module) {
      const allKeys = this.getModuleFunctionKeys(module);
      const selectedCount = this.getSelectedFunctionKeys(module).length;
      return selectedCount > 0 && selectedCount < allKeys.length;
    },

    functionSelectionSummary(module) {
      const allKeys = this.getModuleFunctionKeys(module);
      return ncfT(
        'NeuCharChat.FunctionSelection.Summary',
        this.getSelectedFunctionKeys(module).length,
        allKeys.length);
    },

    toggleFunctionSelection(module, key) {
      if (!module || !this.selectedModuleUids.includes(module.uid)) {
        return;
      }

      const selected = new Set(this.getSelectedFunctionKeys(module));
      if (selected.has(key)) {
        selected.delete(key);
      } else {
        selected.add(key);
      }

      const allKeys = this.getModuleFunctionKeys(module);
      if (selected.size === allKeys.length) {
        this.$delete(this.selectedFunctionKeysByModule, module.uid);
      } else {
        this.$set(this.selectedFunctionKeysByModule, module.uid, Array.from(selected));
      }
      this.persistSelectedFunctionKeysByModule();
    },

    handleSelectAllFunctions(module, checked) {
      if (!module || !this.selectedModuleUids.includes(module.uid)) {
        return;
      }

      if (checked) {
        this.$delete(this.selectedFunctionKeysByModule, module.uid);
      } else {
        this.$set(this.selectedFunctionKeysByModule, module.uid, []);
      }
      this.persistSelectedFunctionKeysByModule();
    },

    buildModuleFunctionSelectionPayload() {
      return this.selectedModules.reduce((result, module) => {
        const keys = this.getModuleFunctionKeysForRequest(module);
        if (keys !== null) {
          result[module.uid] = keys;
        }
        return result;
      }, {});
    },

    async ensureModuleOptionsLoaded(forceReload) {
      if (!forceReload && this.availableModules.length > 0) {
        return;
      }

      this.loadingModuleOptions = true;
      this.loadingWorkflowOptions = true;
      this.loadingConnectorOptions = true;
      try {
        const [moduleResult, workflowResult, connectorResult] = await Promise.all([
          service.get('/Admin/Index?handler=XncfOpening'),
          service.get('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.GetAvailableWorkflowsAsync'),
          service.get('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.GetAvailableConnectorsAsync')
        ]);
        const moduleList = (moduleResult.data && moduleResult.data.data) ? moduleResult.data.data : [];
        this.availableModules = moduleList.map((item) => this.normalizeModuleItem(item));
        const workflowList = workflowResult.data && workflowResult.data.success && workflowResult.data.data
          ? workflowResult.data.data.workflows || []
          : [];
        this.availableWorkflows = workflowList.map((item) => this.normalizeWorkflowItem(item));
        const connectorList = connectorResult.data && connectorResult.data.success && connectorResult.data.data
          ? connectorResult.data.data.connectors || []
          : [];
        this.availableConnectors = connectorList.map((item) => this.normalizeConnectorItem(item));
        this.selectedConnectorInstanceIds = this.selectedConnectorInstanceIds.filter(id =>
          this.availableConnectors.some(item => item.instanceId === id));
        this.syncSelectedModulesFromUids();
        this.syncSelectedWorkflowsFromIds();
        this.ensurePreviewModule();
        this.ensurePreviewWorkflow();
        this.ensurePreviewConnector();
      } catch (error) {
        console.error('加载模块列表失败:', error);
        this.$message.error(ncfT('NeuCharChat.LoadModulesFailedRetry'));
      } finally {
        this.loadingModuleOptions = false;
        this.loadingWorkflowOptions = false;
        this.loadingConnectorOptions = false;
      }
    },

    async ensureWorkspaceOptionsLoaded() {
      if (!this.isSuperAdmin || this.availableWorkspaces.length > 0) {
        return;
      }

      this.loadingWorkspaceOptions = true;
      try {
        const response = await service.get('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.GetWorkspaceOptionsAsync');
        const workspaceData = response.data && response.data.success && response.data.data
          ? response.data.data
          : {};
        this.availableWorkspaces = workspaceData.workspaces || [];
        this.workspaceRuntimeExecutionEnabled = !!workspaceData.runtimeExecutionEnabled;
        this.workspaceRuntimeProvider = workspaceData.runtimeProvider || '';
        this.workspaceRuntimeIsolationLevel = workspaceData.runtimeIsolationLevel || '';
      } catch (error) {
        console.error('加载 Workspace 列表失败:', error);
        this.$message.error('加载 Workspace 列表失败。');
      } finally {
        this.loadingWorkspaceOptions = false;
      }
    },

    async createWorkspace() {
      if (!this.isSuperAdmin) {
        return;
      }

      this.createWorkspaceName = '';
      this.createWorkspaceDialogVisible = true;
    },

    async submitCreateWorkspace() {
      if (!this.isSuperAdmin || !this.createWorkspaceName || !this.createWorkspaceName.trim()) {
        this.$message.warning('请输入 Workspace 名称。');
        return;
      }

      this.creatingWorkspace = true;
      try {
        const response = await service.post('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.CreateWorkspaceAsync', { name: this.createWorkspaceName.trim() });
        if (response.data && response.data.success && response.data.data) {
          this.availableWorkspaces.unshift(response.data.data);
          this.selectedWorkspaceId = response.data.data.id;
          this.createWorkspaceDialogVisible = false;
          this.$message.success('Workspace 创建成功。');
        } else {
          this.$message.error((response.data && response.data.errorMessage) || '创建 Workspace 失败。');
        }
      } catch (error) {
        console.error('创建 Workspace 失败:', error);
        this.$message.error('创建 Workspace 失败。');
      } finally {
        this.creatingWorkspace = false;
      }
    },

    async openModuleSelector() {
      await this.ensureModuleOptionsLoaded(false);
      this.moduleSelectorSessionId = 0;
      this.selectedModuleUids = this.selectedModules.map((item) => item.uid);
      this.selectedWorkflowIds = this.selectedWorkflows.map((item) => item.id);
      this.selectedConnectorInstanceIds = this.selectedConnectorInstanceIds.filter(id =>
        this.availableConnectors.some(item => item.instanceId === id));
      this.moduleSelectorTab = 'modules';
      this.ensurePreviewModule();
      this.ensurePreviewWorkflow();
      this.ensurePreviewConnector();
      this.moduleSelectorVisible = true;
    },

    async openCurrentSessionReferenceSelector() {
      if (!(Number(this.currentSessionId) > 0)) return;
      await this.ensureModuleOptionsLoaded(false);
      this.moduleSelectorSessionId = Number(this.currentSessionId);
      const sessionModules = Array.isArray(this.currentSessionModules)
        ? this.currentSessionModules : [];
      const sessionWorkflows = Array.isArray(this.currentSessionWorkflows)
        ? this.currentSessionWorkflows : [];
      this.selectedConnectorInstanceIds = Array.isArray(this.currentSessionConnectorInstanceIds)
        ? this.currentSessionConnectorInstanceIds.slice()
        : [];
      this.persistSelectedConnectorInstanceIds(this.selectedConnectorInstanceIds);
      this.selectedModuleUids = sessionModules
        .map(module => module && (module.xncfModuleUid || module.uid))
        .filter(uid => typeof uid === 'string' && uid.length > 0);
      this.selectedFunctionKeysByModule = {};
      sessionModules.forEach(module => {
        const uid = module && (module.xncfModuleUid || module.uid);
        if (uid && Array.isArray(module.selectedFunctionKeys)) {
          this.$set(this.selectedFunctionKeysByModule, uid, Array.from(new Set(
            module.selectedFunctionKeys.filter(key => typeof key === 'string' && key.length > 0))));
        }
      });
      this.persistSelectedFunctionKeysByModule();
      this.selectedWorkflowIds = sessionWorkflows
        .map(workflow => Number.parseInt(workflow && (workflow.workflowId || workflow.id), 10))
        .filter(id => Number.isInteger(id) && id > 0);
      this.syncSelectedModulesFromUids();
      this.syncSelectedWorkflowsFromIds();
      this.ensurePreviewModule();
      this.ensurePreviewWorkflow();
      this.ensurePreviewConnector();
      this.moduleSelectorVisible = true;
    },

    toggleModuleSelection(uid) {
      const index = this.selectedModuleUids.indexOf(uid);
      if (index >= 0) {
        this.selectedModuleUids.splice(index, 1);
        this.$delete(this.selectedFunctionKeysByModule, uid);
      } else {
        this.selectedModuleUids.push(uid);
      }
      this.persistSelectedFunctionKeysByModule();
    },

    handleSelectAllFiltered(checked) {
      const filteredUids = this.filteredAvailableModules.map((item) => item.uid);
      if (checked) {
        const merged = new Set(this.selectedModuleUids.concat(filteredUids));
        this.selectedModuleUids = Array.from(merged);
      } else {
        this.selectedModuleUids = this.selectedModuleUids.filter((uid) => !filteredUids.includes(uid));
      }
      filteredUids.forEach(uid => this.$delete(this.selectedFunctionKeysByModule, uid));
      this.persistSelectedFunctionKeysByModule();
    },

    toggleWorkflowSelection(id) {
      const index = this.selectedWorkflowIds.indexOf(id);
      if (index >= 0) {
        this.selectedWorkflowIds.splice(index, 1);
      } else {
        this.selectedWorkflowIds.push(id);
      }
    },

    handleSelectAllFilteredWorkflows(checked) {
      const filteredIds = this.filteredAvailableWorkflows.map((item) => item.id);
      if (checked) {
        this.selectedWorkflowIds = Array.from(new Set(this.selectedWorkflowIds.concat(filteredIds)));
      } else {
        this.selectedWorkflowIds = this.selectedWorkflowIds.filter((id) => !filteredIds.includes(id));
      }
    },

    toggleConnectorSelection(instanceId) {
      const index = this.selectedConnectorInstanceIds.indexOf(instanceId);
      if (index >= 0) {
        this.selectedConnectorInstanceIds.splice(index, 1);
      } else {
        this.selectedConnectorInstanceIds.push(instanceId);
      }
      this.persistSelectedConnectorInstanceIds(this.selectedConnectorInstanceIds);
    },

    handleSelectAllFilteredConnectors(checked) {
      const filteredIds = this.filteredAvailableConnectors.map(item => item.instanceId);
      if (checked) {
        this.selectedConnectorInstanceIds = Array.from(new Set(
          this.selectedConnectorInstanceIds.concat(filteredIds)));
      } else {
        this.selectedConnectorInstanceIds = this.selectedConnectorInstanceIds.filter(id =>
          !filteredIds.includes(id));
      }
      this.persistSelectedConnectorInstanceIds(this.selectedConnectorInstanceIds);
    },

    async applyModuleSelection() {
      const uidSet = new Set(this.selectedModuleUids);
      this.selectedModules = this.availableModules.filter((item) => uidSet.has(item.uid));
      const idSet = new Set(this.selectedWorkflowIds);
      this.selectedWorkflows = this.availableWorkflows.filter((item) => idSet.has(item.id));
      const sessionId = Number(this.moduleSelectorSessionId) || 0;
      if (!sessionId) {
        this.moduleSelectorVisible = false;
        return;
      }

      this.savingModuleSelection = true;
      try {
        const moduleResponse = await service.post('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.SetSessionModulesAsync', {
          sessionId,
          modules: this.selectedModules.map(item => ({
            uid: item.uid,
            name: item.name,
            version: item.version || '',
            functionKeys: this.getModuleFunctionKeysForRequest(item)
          }))
        });
        if (!(moduleResponse.data && moduleResponse.data.success)) {
          throw new Error(moduleResponse.data && moduleResponse.data.errorMessage
            || ncfT('NeuCharChat.SessionReferencesSaveFailed'));
        }

        const workflowResponse = await service.post('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.SetSessionWorkflowsAsync', {
          sessionId,
          workflowIds: this.selectedWorkflows.map(item => item.id)
        });
        if (!(workflowResponse.data && workflowResponse.data.success)) {
          throw new Error(workflowResponse.data && workflowResponse.data.errorMessage
            || ncfT('NeuCharChat.SessionReferencesSaveFailed'));
        }

        const connectorInstanceIdsToSave = this.currentSessionConnectorInstanceIds === null
          && this.selectedConnectorInstanceIds.length === 0
          ? null
          : this.selectedConnectorInstanceIds.slice();
        const connectorResponse = await service.post('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.SetSessionConnectorsAsync', {
          sessionId,
          connectorInstanceIds: connectorInstanceIdsToSave
        });
        if (!(connectorResponse.data && connectorResponse.data.success)) {
          throw new Error(connectorResponse.data && connectorResponse.data.errorMessage
            || ncfT('NeuCharChat.SessionReferencesSaveFailed'));
        }

        if (Number(this.currentSessionId) === sessionId) {
          this.currentSessionModules = this.selectedModules.map(item => ({
            xncfModuleUid: item.uid,
            moduleName: item.name,
            displayName: item.name,
            moduleVersion: item.version || '',
            moduleDescription: item.description || '',
            icon: item.icon || 'fa fa-cube',
            menus: item.menus || [],
            functions: item.functions || [],
            selectedFunctionKeys: this.getModuleFunctionKeysForRequest(item)
          }));
          this.currentSessionWorkflows = this.selectedWorkflows.map(item => ({
            workflowId: item.id,
            workflowName: item.name,
            workflowDescription: item.description || '',
            parameters: item.parameters || []
          }));
          this.currentSessionConnectorInstanceIds = connectorInstanceIdsToSave;
        }
        this.moduleSelectorVisible = false;
        this.moduleSelectorSessionId = 0;
        this.$message.success(ncfT('NeuCharChat.SessionReferencesSaved'));
      } catch (error) {
        console.error('保存当前会话引用失败:', error);
        this.$message.error(error.message || ncfT('NeuCharChat.SessionReferencesSaveFailed'));
      } finally {
        this.savingModuleSelection = false;
      }
    },

    clearModuleSelectionInDialog() {
      this.selectedModuleUids = [];
      this.selectedWorkflowIds = [];
      this.selectedConnectorInstanceIds = [];
      this.selectedFunctionKeysByModule = {};
      this.persistSelectedFunctionKeysByModule();
      this.persistSelectedConnectorInstanceIds(this.selectedConnectorInstanceIds);
    },

    removeModule(uid) {
      this.selectedModules = this.selectedModules.filter((item) => item.uid !== uid);
      this.$delete(this.selectedFunctionKeysByModule, uid);
      this.persistSelectedFunctionKeysByModule();
    },

    removeWorkflow(id) {
      this.selectedWorkflows = this.selectedWorkflows.filter((item) => item.id !== id);
    },

    clearSelectedModules() {
      this.selectedModules = [];
      this.selectedWorkflows = [];
      this.selectedConnectorInstanceIds = [];
      this.selectedFunctionKeysByModule = {};
      this.persistSelectedFunctionKeysByModule();
      this.persistSelectedConnectorInstanceIds(this.selectedConnectorInstanceIds);
    },

    prepareCurrentSessionWorkspaceSettings() {
      this.editingSessionWorkspaceWriteEnabled = !!this.currentSessionWorkspaceWriteEnabled;
      this.editingSessionWorkspaceCliEnabled = !!this.currentSessionWorkspaceCliEnabled;
    },

    async saveCurrentSessionWorkspaceSettings() {
      const sessionId = Number(this.currentSessionId) || 0;
      if (!sessionId || this.savingSessionWorkspaceSettings) return;

      this.savingSessionWorkspaceSettings = true;
      try {
        const response = await service.post('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.SetSessionWorkspaceSettingsAsync', {
          sessionId,
          workspaceWriteEnabled: !!this.editingSessionWorkspaceWriteEnabled,
          workspaceCliEnabled: !!this.editingSessionWorkspaceWriteEnabled
            && !!this.editingSessionWorkspaceCliEnabled
        });
        if (!(response.data && response.data.success && response.data.data)) {
          throw new Error(response.data && response.data.errorMessage
            || ncfT('NeuCharChat.WorkspaceSettingsSaveFailed'));
        }

        if (Number(this.currentSessionId) === sessionId) {
          this.currentSessionWorkspaceWriteEnabled = !!response.data.data.workspaceWriteEnabled;
          this.currentSessionWorkspaceCliEnabled = !!response.data.data.workspaceCliEnabled;
          this.currentSessionWorkspaceRuntimeExecutionEnabled =
            !!response.data.data.workspaceRuntimeExecutionEnabled;
          this.workspaceWriteEnabled = this.currentSessionWorkspaceWriteEnabled;
          this.workspaceCliEnabled = this.currentSessionWorkspaceCliEnabled;
        }
        this.currentSessionWorkspacePopoverVisible = false;
        this.$message.success(ncfT('NeuCharChat.WorkspaceSettingsSaved'));
      } catch (error) {
        console.error('保存会话 Workspace 权限失败:', error);
        this.$message.error(error.message || ncfT('NeuCharChat.WorkspaceSettingsSaveFailed'));
      } finally {
        this.savingSessionWorkspaceSettings = false;
      }
    },

    launcherSessionRequest(title) {
      return {
        initialMessage: '', title,
        aiModelId: this.normalizeAiModelId(this.launcherAiModelId),
        moduleUids: this.selectedModules.map(item => item.uid),
        moduleFunctionKeys: this.buildModuleFunctionSelectionPayload(),
        connectorInstanceIds: this.selectedConnectorInstanceIds.length > 0
          ? this.selectedConnectorInstanceIds.slice()
          : null,
        workflowIds: this.selectedWorkflows.map(item => item.id),
        mode: typeof this.chatModeValue === 'function'
          ? this.chatModeValue(this.launcherChatMode)
          : this.launcherChatMode === 'execute' ? 2 : this.launcherChatMode === 'plan' || this.launcherChatMode === 'harness' ? 1 : 0,
        maxOutputTokens: this.chatMaxOutputTokens || 2000,
        harnessOptions: typeof this.buildHarnessOptions === 'function'
          ? this.buildHarnessOptions()
          : {
            maxIterations: 32,
            maxOutputTokens: this.chatMaxOutputTokens || 2000,
            disableTodoProvider: false,
            disableCompaction: false,
            enableFileMemory: false,
            enableAgentSkillsProvider: false,
            enableWebSearch: false
          },
        useMemory: !!this.launcherUseMemory,
        memoryMode: this.launcherMemoryMode,
        workspaceId: this.isSuperAdmin ? this.selectedWorkspaceId || null : null,
        workspaceWriteEnabled: this.isSuperAdmin && !!this.selectedWorkspaceId && this.workspaceWriteEnabled,
        workspaceCliEnabled: this.isSuperAdmin && !!this.selectedWorkspaceId
          && !!this.workspaceRuntimeExecutionEnabled && this.workspaceCliEnabled
      };
    },

    async startChatSession() {
      if (typeof this.closeWorkspaceMention === 'function') this.closeWorkspaceMention();
      if ((!this.chatInputText || this.chatInputText.trim().length === 0)
        && (!this.pendingAttachments || this.pendingAttachments.length === 0)) {
        this.$message.warning(ncfT('NeuCharChat.InputRequired'));
        return;
      }

      this.isCreatingSession = true;
      try {
        const references = typeof this.capturePromptReferences === 'function'
          ? this.capturePromptReferences('promptLauncherInput') : [];
        const initialMessage = references.length ? this.chatInputText : this.chatInputText.trim();
        const requestData = this.launcherSessionRequest(initialMessage);

        const response = await service.post('/api/Senparc.Xncf.NeuCharChat/NeuCharChatAppService/Xncf.NeuCharChat_NeuCharChatAppService.CreateSessionAsync', requestData);
        if (response.data && response.data.success && response.data.data) {
          const sessionId = response.data.data.sessionId;
          const responseMode = response.data.data.mode;
          this.setSessionAiModelId(sessionId, this.launcherAiModelId);
          this.setSessionMode(sessionId, responseMode);
          const pendingMessage = references.length ? initialMessage : response.data.data.initialMessage || initialMessage;
          if (typeof this.openCreatedChatSession === 'function') {
            sessionStorage.removeItem(`ncf.admin.chat.initialMessage.${sessionId}`);
            await this.openCreatedChatSession(sessionId, pendingMessage, references, responseMode);
            return;
          }
          sessionStorage.setItem(`ncf.admin.chat.initialMessage.${sessionId}`, pendingMessage);
          if (references.length) {
            sessionStorage.setItem(`ncf.admin.chat.initialReferences.${sessionId}`, JSON.stringify(references));
          }
          window.location.href = '/Admin/NeuCharChat/Chat?sessionId=' + sessionId
            + '&mode=' + String(Number.isInteger(responseMode)
              ? responseMode
              : (typeof this.chatModeValue === 'function'
                ? this.chatModeValue(this.launcherChatMode)
                : this.launcherChatMode === 'execute' ? '2' : this.launcherChatMode === 'plan' || this.launcherChatMode === 'harness' ? '1' : '0'))
            + '#session-' + sessionId;
          return;
        }

        window.ncfShowNeuCharChatMessage(
          this,
          'error',
          (response.data && response.data.errorMessage) || ncfT('NeuCharChat.CreateSessionFailed'));
      } catch (error) {
        console.error('创建会话失败:', error);
        window.ncfShowNeuCharChatMessage(this, 'error', ncfT('NeuCharChat.CreateSessionFailedRetry'));
      } finally {
        this.isCreatingSession = false;
      }
    }
  }
};
