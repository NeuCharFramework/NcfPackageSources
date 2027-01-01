/*
 * Defines the shared reactive state used by the Agents Manager Vue application.
 * Note: this file and the agents-app-*.js series are loaded in the order defined by three-loader.js,
 * depends on global variables (top-level classic-script vars are attached to window); do not import separately.
 */

var AgentsAppData = {
      devHost: 'http://pr-felixj.frp.senparc.com',
      elSize: 'medium',
      tabsActiveName: 'first', // first(agent) second(group) third(task)

      visible: {
        drawerAgent: false, // agent add|edit
        drawerRemoteAgent: false,
        dialogRemoteAgentEditor: false,
        dialogPublishedA2A: false,
        dialogGroupAgent: false, // agent adddialog
        drawerGroup: false, // group add|edit
        drawerGroupStart: false, // group start 
        dialogAgentParameter: false,
        dialogTaskDescription: false, // taskdescription
        dialogTaskEvaluation: false, // task evaluationpage
        dialogMcpTools: false,
        drawerFunctionBindings: false,
        drawerMcpSelect: false,
      },
      taskStateText: {
        0: ncfST('Frontend.AgentsManager.Waiting'),  // wait Waiting stand #3376cd
        1: ncfST('Frontend.AgentsManager.Chatting'),
        2: ncfST('Frontend.AgentsManager.Paused'),
        3: ncfST('Frontend.AgentsManager.Done'), // complete Finished success #67C23A
        4: ncfST('Frontend.AgentsManager.Cancel'),
        5: ncfST('Frontend.AgentsManager.Failed'),
      },
      taskStateColor: {
        0: 'waitColor',
        1: 'chartColor',
        2: 'chartColor',
        3: 'successColor',
        4: 'cancelledColor',
        5: 'errorColor',
      },
      taskStateIcon: {
        0: 'fas fa-clock',
        1: 'fas fa-spinner fa-pulse',
        2: 'fas fa-play-circle',
        3: 'fas fa-check-circle', // el-icon-success
        4: 'fal fa-minus-circle fa-rotate-45',
        5: 'fas fa-times-circle',// el-icon-error
      },
      agentStateText: {
        1: ncfST('Frontend.AgentsManager.Standby'),
        2: ncfST('Frontend.AgentsManager.Running'),
        3: ncfST('Frontend.AgentsManager.Disabled'),
      },
      agentStateColor: {
        1: 'standColor',
        2: 'proceColor',
        3: 'stopColor',
      },
      agentAvatarList: [
        '/images/AgentsManager/avatar/avatar1.png',
        '/images/AgentsManager/avatar/avatar2.png',
        '/images/AgentsManager/avatar/avatar3.png',
        '/images/AgentsManager/avatar/avatar4.png',
        '/images/AgentsManager/avatar/avatar5.png',
      ],
      // agent ---start
      agentQueryList: {
        pageIndex: 0,
        pageSize: 0,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      agentFCPVisible: false,
      agentFilterCriteria: [
        {
          label: ncfST('Frontend.AgentsManager.All'),
          value: 'all',
          checked: true
        },
        {
          label: ncfST('Frontend.AgentsManager.Running'),
          value: 'proce',
          checked: false
        },
        {
          label: ncfST('Frontend.AgentsManager.Disabled'),
          value: 'stop',
          checked: false
        },
        {
          label: ncfST('Frontend.AgentsManager.Standby'),
          value: 'stand',
          checked: false
        }
      ],
      agentList: [],
      listLoading: {
        agent: false,
        group: false,
        task: false,
        agentGroup: false,
        agentTask: false,
        groupTask: false,
        agentGroupTask: false
      },
      listLoaded: {
        agent: false,
        group: false,
        task: false,
        agentGroup: false,
        agentTask: false,
        groupTask: false,
        agentGroupTask: false
      },
      detailsLoading: {
        agent: false,
        group: false
      },
      detailsLoaded: {
        agent: false,
        task: false
      },
      remoteAgentQueryList: {
        pageIndex: 0,
        pageSize: 0,
        filter: '',
      },
      remoteAgentList: [],
      remoteAgentBatchTesting: false,
      remoteAgentTestingIds: {},
      remoteAgentForm: {
        id: 0,
        name: '',
        description: '',
        enable: true,
        protocol: 0,
        agentCardUrl: '',
        authenticationMode: 0,
        authHeaderName: '',
        authSecretKey: '',
        timeoutSeconds: 60,
      },
      remoteAgentFormRules: {
        name: [{ required: true, message: ncfST('Frontend.AgentsManager.EnterAgentName'), trigger: 'blur' }],
        agentCardUrl: [{ required: true, message: ncfST('Frontend.AgentsManager.AgentCardURL'), trigger: 'blur' }]
      },
      publishedA2AForm: {
        id: 0,
        agentTemplateId: 0,
        publicAgentKey: '',
        enable: false,
        cardName: '',
        cardDescription: '',
        skillId: 'chat',
        skillName: '',
        skillDescription: '',
        allowFunctionCalls: false,
        maxInputCharacters: 12000,
        authenticationMode: 0,
        authHeaderName: '',
        authSecretKey: '',
        agentCardUrl: ''
      },
      publishedA2AFormRules: {
        publicAgentKey: [{ required: true, message: ncfST('Frontend.AgentsManager.PublicIdentifier'), trigger: 'blur' }]
      },
      knowledgeBaseOptions: [],
      knowledgeBaseOptionsLoaded: false,
      fillCardNum: 0,
      agentListElResizeObserver: null,
      scrollbarAgentIndex: '',
      agentDetails: '',

      agentDetailsTabsActiveName: 'first', // first(group) second(task)

      agentDetailsGroupQueryList: {
        pageIndex: 0,
        pageSize: 0,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      agentDetailsGroupList: [],
      agentDetailsGroupShowType: '1',
      agentDetailsGroupIndex: 0,
      agentDetailsGroupDetails: '',
      agentDetailsGroupTaskQueryList: {
        pageIndex: 0,
        pageSize: 0,
        chatGroupId: null,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      agentGroupTaskSelection: [],
      agentDetailsGroupTaskList: [], // group task list
      agentDetailsGroupTaskHistoryList: [],
      agentDetailsGroupDetailsTaskDetails: '',
      agentDetailsGroupTaskMemberList: [],
      agentGroupTaskMemberfilter: '',
      agentGroupTaskMemberfilterList: [],

      agentDetailsTaskQueryList: {
        pageIndex: 0,
        pageSize: 0,
        chatGroupId: null,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      agentDetailsTaskIndex: 0,
      agentDetailsTaskList: [],
      agentDetailsTaskDetails: '',
      agentDetailsTaskHistoryList: [],
      agentDetailsTaskMemberList: [],
      agentTaskMemberfilter: '',
      agentTaskMemberfilterList: [],
      // agent ---end
      // group ---start
      groupQueryList: {
        pageIndex: 0,
        pageSize: 0,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      groupFCPVisible: false,
      groupFilterCriteria: [
        {
          label: ncfST('Frontend.AgentsManager.All'),
          value: 'all',
          checked: true
        },
        {
          label: ncfST('Frontend.AgentsManager.Running'),
          value: 'proce',
          checked: false
        },
        {
          label: ncfST('Frontend.AgentsManager.Disabled'),
          value: 'stop',
          checked: false
        },
        {
          label: ncfST('Frontend.AgentsManager.Standby'),
          value: 'stand',
          checked: false
        }
      ],
      groupTreeDefaultProps: {
        children: 'children',
        label: 'name'
      },
      groupTreeData: [],
      groupSelection: [],
      groupList: [],
      groupShowType: '1',
      scrollbarGroupIndex: '',
      groupDetails: '',
      groupTaskQueryList: {
        pageIndex: 0,
        pageSize: 0,
        chatGroupId: null,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      groupTaskSelection: [],
      groupTaskList: [],
      groupTaskListLastNew: [],
      groupTaskDetails: '',
      groupTaskHistoryList: [],
      groupTaskMemberList: [],
      groupTaskMemberfilter: '',
      groupTaskMemberfilterList: [],
      // group add|edit agent
      groupAgentQueryList: {
        pageIndex: 0,
        pageSize: 0,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      isGetGroupAgent: false,
      groupAgentList: [],
      groupAgentTotal: 0,
      isGetGroupRemoteAgent: false,
      groupRemoteAgentList: [],
      groupRemoteAgentQueryList: {
        pageIndex: 0,
        pageSize: 0,
        filter: '',
      },
      // group ---end
      // task task ---start
      taskQueryList: {
        pageIndex: 0,
        pageSize: 0,
        chatGroupId: null,
        filter: '', // filter text
        timeSort: false, // descending by default
        proce: false, // in progress
        stop: false, // disabled
        stand: false, // standby
      },
      taskArchiveScope: 'active', // active | archived | all
      taskArchiveScopeOptions: [
        { label: ncfST('Frontend.AgentsManager.ActiveTasks'), value: 'active' },
        { label: ncfST('Frontend.AgentsManager.Archive'), value: 'archived' },
        { label: ncfST('Frontend.AgentsManager.All'), value: 'all' }
      ],
      taskArchiveSavingId: 0,
      taskFCPVisible: false,
      taskFilterCriteria: [
        {
          label: ncfST('Frontend.AgentsManager.All'),
          value: 'all',
          checked: true
        },
        {
          label: ncfST('Frontend.AgentsManager.Running'),
          value: 'proce',
          checked: false
        },
        {
          label: ncfST('Frontend.AgentsManager.Disabled'),
          value: 'stop',
          checked: false
        },
        {
          label: ncfST('Frontend.AgentsManager.Standby'),
          value: 'stand',
          checked: false
        }
      ],
      scrollbarTaskIndex: '',
      taskSelection: [],
      taskList: [],
      taskDetails: '',
      taskHistoryList: [],
      taskMemberList: [],
      taskMemberfilter: '',
      taskMemberfilterList: [],
      taskDetailRequestTokens: {
        task: 0,
        agentTask: 0,
        agentGroupTask: 0,
        groupTask: 0
      },
      taskConversationLoading: {
        task: false,
        agentTask: false,
        agentGroupTask: false,
        groupTask: false
      },
      taskConversationCache: {},
      taskConversationCacheOrder: [],
      // task task ---end
      // agent add|edit
      agentForm: {
        id: 0,
        name: '', // name
        systemMessageType: '1',
        systemMessage: '', // 
        enable: true, // whether enabled
        description: '', // description
        hookRobotType: 0,
        hookRobotParameter: '',
        avastar: '/images/AgentsManager/avatar/avatar1.png',
        functionCallNames: '',
        functionBindings: [],
        mcpEndpoints: '', // MCP Endpoints
        knowledgeBaseId: null,
        modelBinding: 0,
        aiModelId: null,
        connectorInstanceIds: [],
      },

      agentSystemMessageTypeDetectionPending: false,
      agentPromptConversionLoading: false,
      agentFormRules: {
        name: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'blur' },
        ],
        systemMessage: [
          { required: true, message: ncfST('Frontend.AgentsManager.SelectAlternate'), trigger: 'change' },
        ],
        // description: [
        //     { required: true, message: 'please enter a value', trigger: 'blur' },
        // ],
        hookRobotType: [
          { required: true, message: ncfST('Frontend.AgentsManager.SelectAlternate'), trigger: 'change' },
        ],
        // hookRobotParameter: [
        //     { required: true, message: 'please enter a value', trigger: 'blur' },
        // ],
        avastar: [
          { required: true, message: ncfST('Frontend.AgentsManager.SelectAlternate'), trigger: 'change' },
        ],
        functionCallNames: [
          { required: false, message: ncfST('Frontend.AgentsManager.EnterTheFunctionCallName'), trigger: 'change' }
        ]
      },
      // group add|edit
      groupForm: {
        enable: true,
        name: '', // name
        members: [],
        remoteMembers: [],
        description: '', // description
        contextSharingMode: null,
        adminAgentTemplateId: '',
        enterAgentTemplateId: '',
        includeHumanParticipant: false
      },
      groupFormRules: {
        name: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'blur' },
        ],
        members: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'change' },
        ],
        adminAgentTemplateId: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'change' },
        ],
        enterAgentTemplateId: [
          { required: true, message: ncfST('Frontend.AgentsManager.SelectAlternate'), trigger: 'change' },
        ],
        // description: [
        //     { required: true, message: 'please enter a value', trigger: 'blur' },
        // ],
      },
      // group start
      groupStartForm: {
        groupName: '', // groupname
        chatGroupId: '', // groupid
        name: '',
        aiModelId: '', // model id
        promptCommand: '', // taskdescription
        personality: true,
        requireHumanApproval: false,
        humanInTheLoopLevel: 0,
        pluginToolPermission: 0,
        mcpToolPermission: 0,
        includeHumanParticipant: false,
        chatMaxRound: 20,
        description: '',
        limitConnectors: false,
        connectorInstanceIds: []
      },
      groupStartParticipants: [],
      groupStartParticipantLoading: false,
      groupStartHumanParticipantTouched: false,
      groupStartPromptCaretStart: 0,
      groupStartPromptCaretEnd: 0,
      groupStartFormRules: {
        chatGroupId: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'blur' },
        ],
        name: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'blur' },
        ],
        aiModelId: [
          { required: true, message: ncfST('Frontend.AgentsManager.SelectAlternate'), trigger: 'change' },
        ],
        promptCommand: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'blur' },
        ],
      },
      // task evaluation
      evaluationForm: {
        score: '',
        evaluation: ''
      },
      evaluationFormRules: {
        // change
        score: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'blur' },
        ],
        evaluation: [
          { required: true, message: ncfST('Frontend.AgentsManager.PleaseFillIn'), trigger: 'blur' },
        ]
      },

      historyTimer: {},

      taskListRetryTimer: {},

      historyStream: {},
      historyStreamSilentTimer: {},
      historyStreamingDrafts: {},
      humanApprovalRequests: {},
      toolApprovalDialogVisible: false,
      toolApprovalRequest: null,
      toolApprovalArgumentText: '',
      toolApprovalQueue: [],
      toolApprovalSubmitting: false,
      humanReplyDialogVisible: false,
      humanReplyRequest: null,
      humanReplyText: '',
      humanReplySubmitting: false,
      usageAnalyticsVisible: false,
      usageAnalyticsLoading: false,
      usageAnalyticsTaskId: null,
      usageAnalyticsTaskName: '',
      usageAnalyticsDateRange: [],
      usageAnalyticsAgentId: '',
      usageAnalyticsAgentOptions: [],
      usageAnalyticsData: {
        overview: {
          messageCount: 0,
          promptTokens: 0,
          completionTokens: 0,
          totalTokens: 0,
          averageResponseMilliseconds: 0,
          minResponseMilliseconds: 0,
          maxResponseMilliseconds: 0,
          p95ResponseMilliseconds: 0,
        },
        roundStats: [],
        agentStats: [],
        timelineStats: [],
      },

      agentParameterTabsValue: '',
      agentParameterList: [],
      // descriptioncontent
      describeContent: '',
      taskDescriptionDetails: null,
      functionCallInputVisible: false,
      functionCallInputValue: '',
      functionCallTags: [],
      pluginTypes: [],
      functionBindingCatalog: {
        functions: [],
        plugins: [],
        workflows: [],
        currentBindings: []
      },
      functionBindingTab: 'function',
      functionBindingSearch: '',
      functionBindingLoading: false,
      functionBindingSaving: false,
      agentAutoAttachXncf: false,
      editorFormInitialSnapshots: {},
      // MCP Endpointsrelated
      mcpEndpointInputVisible: false,
      mcpEndpointNameValue: '',
      mcpEndpointUrlValue: '',
      mcpEndpointEditMode: false,
      mcpEndpointOriginalName: '',
      mcpSelectLoading: false,
      mcpSelectSearch: '',
      mcpSelectMessage: '',
      mcpModuleAvailable: false,
      mcpEndpointOptions: [],
      connectorOptions: [],
      connectorOptionsLoading: false,
      currentMcpTools: [],
      agentListViewMode: 'panel',
      agentStatisticMetric: 'totalTokens',
      agentStatisticMetricOptions: [
        { value: 'totalTokens', label: ncfST('Frontend.AgentsManager.TotalToken'), unit: 'Token' },
        { value: 'completedConversationRounds', label: ncfST('Frontend.AgentsManager.CompletedRounds'), unit: ncfST('Frontend.AgentsManager.Round') },
        { value: 'chattingCount', label: ncfST('Frontend.AgentsManager.Chat'), unit: ncfST('Frontend.AgentsManager.Agents') },
        { value: 'score', label: ncfST('Frontend.AgentsManager.Score'), unit: ncfST('Frontend.AgentsManager.Score') }
      ],
      agentGraphSnapshot: {
        agents: [],
        groups: [],
        links: [],
        collaborations: [],
        tasks: []
      },
      agentGraphPollingTimer: null,
      hoveredAgentGroupId: null,
      agentGraph3d: null,
      agentGraphFilterGroupId: null,
      agentGraphFilterTaskStatuses: [],
      agentGraphShowOnlyActiveGroup: false,
      agentGraphRequesting: false,
      agentGraphFocus: {
        groupId: null,
        locked: false
      },
      agentGraphFocusedAgent: null,
      agentGraphLastSignature: '',
      agentGraphLastRefreshAt: null,
      agentGraphLastRenderAt: null,
      agentGraphRenderCount: 0,
      quickJumpGroupId: null,
      quickJumpTaskId: null,
      quickJumpTaskOptions: [],
      hashChangeHandler: null,
      isApplyingHashRoute: false,
};

