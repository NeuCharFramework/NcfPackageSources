/**

 * @param {Function} func

 * @param {number} wait

 * @param {boolean} immediate

 * @return {*}

 */
function debounce(func, wait, immediate) {
    let timeout, args, context, timestamp, result
    const later = function () {

        const last = +new Date() - timestamp


        if (last < wait && last > 0) {
            timeout = setTimeout(later, wait - last)
        } else {
            timeout = null

            if (!immediate) {
                result = func.apply(context, args)
                if (!timeout) context = args = null
            }
        }
    }

    return function (...args) {
        context = this
        timestamp = +new Date()
        const callNow = immediate && !timeout

        if (!timeout) timeout = setTimeout(later, wait)
        if (callNow) {
            result = func.apply(context, args)
            context = args = null
        }

        return result
    }
}

/**

 * This is just a simple version of deep copy

 * Has a lot of edge cases bug

 * If you want to use a perfect deep copy, use lodash's _.cloneDeep

 * @param {Object} source

 * @returns {Object}

 */
function deepClone(source) {
    if (!source && typeof source !== 'object') {
        throw new Error('error arguments', 'deepClone')
    }
    const targetObj = source.constructor === Array ? [] : {}
    Object.keys(source).forEach(keys => {
        if (source[keys] && typeof source[keys] === 'object') {
            targetObj[keys] = deepClone(source[keys])
        } else {
            targetObj[keys] = source[keys]
        }
    })
    return targetObj
}

/**

 * Determines whether the supplied value is numeric.

 * Determines whether the supplied value is numeric.

 */
function isNumber(val) {
    // return !isNaN(val) && (typeof val === 'number' || !isNaN(Number(val)))
    return !isNaN(val) && val !== '' && (typeof val === 'number' || !isNaN(Number()))
}

/**

 * Determines whether the supplied object has no own properties.

 * Determines whether the supplied object has no own properties.

 */
function isObjEmpty(obj) {
    return Object.keys(obj).length === 0;
}
var app = new Vue({
    el: "#app",
    data() {
        return {
            devHost: 'http://pr-felixj.frp.senparc.com',
            elSize: 'medium',
            layoutName: '',
            isEditLayoutName: false,

            loadingAddMenu: false,

            layoutMenuActive: 0,
            layoutComponentActive: '',
            layoutComponentActiveType: '',
            columnActiveIndex: '',

            dragStarIndex: '',
            dragEnterIndex: '',

            layoutMenuList: [
                {
                    name: ncfST('Frontend.DynamicData.MenuOne'),
                    isEditName: false,
                    layoutList: []
                }
            ],

            layoutComponentsList: [],


            tabsOverallActiveName: 'first',
            setUpActiveName: 'first',

            columnForm: {
                dataSheet: '',
                allChecked: false,

                columnData: []
            },

            addColumnVisible: false,
            addColumnForm: {},
            // datasettings
            dataSetForm: {
                filterCriteriaLen: 0,
                filterCriteria: [],
                sortingRules: [],
                allFilterChecked: true,
                filterFieldLen: 0,
                filterFieldList: [],
                queryScope: '',
            },

            tableStyleForm: {
                stripe: false,
                border: false,
                showHeader: true,
                height: '',
                size: 'medium',
                columnData: []
            },

            paginationForm: {
                enable: false,
                small: false,
                background: false,
                hideOnSinglePage: false,
                pagerCount: 7,
                pageSizes: [10, 20, 30],
                position: 'bottom-end',
                allCheckedLayout: false,
                layout: [{
                    name: 'total',
                    checked: false,
                }, {
                    name: 'sizes',
                    checked: false,
                }, {
                    name: 'prev',
                    checked: true,
                }, {
                    name: 'pager',
                    checked: true,
                }, {
                    name: 'next',
                    checked: true,
                }, {
                    name: 'jumper',
                    checked: false,
                }]
            },
            paginationFormRules: [],
            pageSizesOpt: [10, 20, 30, 40, 50, 100],
            positionClassOpt: {
                'top': 'flex-jc',
                'top-start': 'flex-js',
                'top-end': 'flex-je',
                'bottom': 'flex-jc',
                'bottom-start': 'flex-js',
                'bottom-end': 'flex-je'
            },
            pageSizesPositionOpt: ['top', 'top-start', 'top-end', 'bottom', 'bottom-start', 'bottom-end'],

            customColumnBtnForm: {
                name: '',
                property: '',
                type: '',
                disable: false,
                enterID: false,
                customIDName: false,
                btnEvent: '',
                componentType: '',
                executionMethod: '',
                interactive: '',
                page: '',
                popupForm: {
                    popupTitleText: ncfST('Frontend.DynamicData.ConfirmDeletingThisRecord'),
                    popupCancelText: ncfST('Frontend.DynamicData.Cancel'),
                    popupConfirmText: ncfST('Frontend.DynamicData.Confirm'),
                    popupPromptContent: ncfST('Frontend.DynamicData.DeletedSuccessfullyAlternate'),
                    popupPromptOften: '1600', // ms
                    popupClosePage: ncfST('Frontend.DynamicData.CloseCurrentPage')
                }
            },

            formStyleForm: {
                size: 'medium',
                labelPosition: 'left', // left right top
                labelWidth: '100',
                // lableFontSize: '16',
                lableColor: '#333',
            },
            // input switch select time-select time-picker date-picker checkbox radio

            formItemOpt: [
                {
                    label: ncfST('Frontend.DynamicData.Input'),
                    value: 'input',
                    disabled: false,
                    children: [
                        {
                            label: ncfST('Frontend.DynamicData.TextInput'),
                            value: 'text',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.TextArea'),
                            value: 'textarea',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.NumberInput'),
                            value: 'number',
                            disabled: false,
                        }
                    ]
                },
                {
                    label: ncfST('Frontend.DynamicData.Switch'),
                    value: 'switch',
                    disabled: false,
                },
                {
                    label: ncfST('Frontend.DynamicData.Selector'),
                    value: 'select',
                    disabled: false,
                },
                {
                    label: ncfST('Frontend.DynamicData.AnyTimePicker'),
                    value: 'timePicker',
                    disabled: false,
                },
                // {

                //     value: 'timeSelect',
                //     disabled: false,
                // },
                {
                    label: ncfST('Frontend.DynamicData.DatePicker'),
                    value: 'date',
                    disabled: false,
                    children: [
                        // datetimerange/daterange/monthrange
                        {
                            label: ncfST('Frontend.DynamicData.YearPicker'),
                            value: 'year',
                            format: '',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.YearPickerMultiple'),
                            value: 'years',
                            format: '',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.MonthPicker'),
                            value: 'month',
                            format: '',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.MonthPickerMultiple'),
                            value: 'months',
                            format: '',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.DatePicker'),
                            value: 'date',
                            format: '',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.DatePickerMultiple'),
                            value: 'dates',
                            format: '',
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.WeekPicker'),
                            value: 'week',
                            format: ncfST('Frontend.DynamicData.YyyyWeekWW'),
                            disabled: false,
                        },
                        {
                            label: ncfST('Frontend.DynamicData.DateAndTimePicker'),
                            value: 'datetime',
                            format: '',
                            disabled: false,
                        }

                    ]
                },
                {
                    label: ncfST('Frontend.DynamicData.Checkbox'),
                    value: 'checkbox',
                    disabled: false,
                },
                {
                    label: ncfST('Frontend.DynamicData.RadioButton'),
                    value: 'radio',
                    disabled: false,
                }
            ],

            formItemTypeOptChildren: [],

            // customSetForm: {





            // },

            // ColumnAttributeSetForm: {










            // },

            formSubmitBtnForm: {
                buttonName: '',
                buttonAttribute: '',
                buttonType: '',
                disableId: false,
                bringinId: false,
                customIdname: false//customidname
            },

            eventSettingForm: {
                buttonEvent: '',
                moduleName: '',
                mannerExecution: '',//executemethod
                selectInteraction: '',
                selectPage: '',
                calldataMethod: '',
            },

            // sheetSettingForm: {





            //     formType: '1',//type












            //     conCeal: '',//hide


            // },
        };
    },
    computed: {
    },
    watch: {

        columnForm: {
            handler: function (val, oldVal) {
                // update the corresponding value after the selected component changes
                if (isNumber(this.layoutComponentActive) && ['table', 'form'].includes(this.layoutComponentActiveType)) {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    // handlingdata
                    const { dataSheet = '', columnData = [] } = val ?? {}
                    const _columnData = []
                    const tableMockItem = {}
                    const tableMockData = []
                    columnData.forEach(item => {
                        if (item.checked) {
                            _columnData.push({
                                columnkey: this.layoutComponentActive,
                                ...item
                            })
                            tableMockItem[item.field] = ncfST('Frontend.DynamicData.MockData')
                        }
                    })

                    const newLayoutComponentItem = {
                        ...layoutComponentItem,
                        dataSheet,
                        columnData: _columnData,
                        columnConfig: {
                            ...val
                        }
                    }

                    if (this.layoutComponentActiveType === 'table') {
                        if (!isObjEmpty(tableMockItem)) {
                            tableMockData.push(tableMockItem)
                        }
                        newLayoutComponentItem.tableMockData = tableMockData
                        const tableStyleColumn = _columnData.map(item => {
                            if (item) {
                                item.checked = false
                                item.fixed = 'left'
                            }
                            return item
                        })
                        this.$set(this.tableStyleForm, 'columnData', tableStyleColumn)
                    }

                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },
        dataSetForm: {
            handler: function (val, oldVal) {
                // update the corresponding value after the selected component changes
                if (isNumber(this.layoutComponentActive) && this.layoutComponentActiveType === 'table') {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    // handlingdata
                    const newLayoutComponentItem = {
                        ...layoutComponentItem,
                        filterConfig: {
                            ...val
                        }
                    }
                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },
        tableStyleForm: {
            handler: function (val, oldVal) {
                // update the corresponding value after the selected component changes
                if (isNumber(this.layoutComponentActive) && this.layoutComponentActiveType === 'table') {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    // handlingdata
                    const { columnData = [] } = val ?? {}
                    const tableColumnFixed = {}
                    columnData.forEach(item => {
                        if (item.checked) {
                            tableColumnFixed[item.field] = item.fixed
                        }
                    })
                    const newLayoutComponentItem = {
                        ...layoutComponentItem,
                        tableColumnFixed,
                        tableConfig: {
                            ...val
                        }
                    }
                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },
        paginationForm: {
            handler: function (val, oldVal) {
                // update the corresponding value after the selected component changes
                if (isNumber(this.layoutComponentActive) && this.layoutComponentActiveType === 'table') {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    // handlingdata
                    const { layout = [] } = val ?? {}
                    const layoutStrArr = []
                    layout.forEach(item => {
                        if (item.checked) {
                            layoutStrArr.push(item.name)
                        }
                    })
                    const newLayoutComponentItem = {
                        ...layoutComponentItem,
                        pagConfig: {
                            ...val,
                            layoutStr: layoutStrArr.join(','),
                        }
                    }
                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },
        // customColumnBtnForm:{},

        addColumnForm: {
            handler: function (val, oldVal) {

                if (isNumber(this.layoutComponentActive) && isNumber(this.columnActiveIndex)) {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    //
                    const tableColumnItem = layoutComponentItem.columnData[this.columnActiveIndex]

                    // handlingdata
                    const newLayoutComponentItem = {
                        ...layoutComponentItem
                    }

                    newLayoutComponentItem.columnData[this.columnActiveIndex] = {
                        ...tableColumnItem,
                        ...val
                    }


                    // if (this.layoutComponentActiveType === 'table' ) {
                    // }
                    // if (this.layoutComponentActiveType === 'form') {
                    // }

                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },

        formStyleForm: {
            handler: function (val, oldVal) {
                // update the corresponding value after the selected component changes
                if (isNumber(this.layoutComponentActive) && this.layoutComponentActiveType === 'form') {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    // handlingdata
                    const newLayoutComponentItem = {
                        ...layoutComponentItem,
                        formConfig: {
                            ...val
                        }
                    }
                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },
        formSubmitBtnForm: {
            handler: function (val, oldVal) {
                // update the corresponding value after the selected component changes
                if (isNumber(this.layoutComponentActive) && this.layoutComponentActiveType === 'form') {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    // handlingdata
                    const newLayoutComponentItem = {
                        ...layoutComponentItem,
                        submitBtnConfig: {
                            ...val
                        }
                    }
                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },
        eventSettingForm: {
            handler: function (val, oldVal) {
                // update the corresponding value after the selected component changes
                if (isNumber(this.layoutComponentActive) && this.layoutComponentActiveType === 'form') {

                    const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                    // handlingdata
                    const newLayoutComponentItem = {
                        ...layoutComponentItem,
                        eventSetConfig: {
                            ...val
                        }
                    }
                    this.setMeunOrComponentData(newLayoutComponentItem)
                }
            },
            // immediate: true,
            deep: true
        },
    },
    created() {
    },
    mounted() {

        // document.addEventListener('click',()=>{});
    },
    beforeDestroy() {

        // document.removeEventListener('click',()=>{})
    },
    methods: {

        componentOccupantShow(item) {
            if (!item.componentType) return true
            if (item.componentType === 'table') {
                return (!item.columnData || !item.columnData.length) && (!item.pagConfig || !item.pagConfig.enable)
            }
            if (item.componentType === 'form') {
                return !item.columnData || !item.columnData.length
            }
            if (item.componentType === 'btn') {
                return false
            }
        },

        addAssembBtnDisabled(addType) {
            if (isNumber(this.layoutComponentActive)) {
                const layoutComponentItem = this.layoutComponentsList[this.layoutComponentActive]
                if (layoutComponentItem && layoutComponentItem.componentType) {
                    return addType !== layoutComponentItem.componentType
                }
                return false
            }
            return true
        },

        setMeunOrComponentData(newComponent) {

            this.$set(this.layoutComponentsList, this.layoutComponentActive, deepClone(newComponent))

            const menuItem = this.layoutMenuList[this.layoutMenuActive]
            menuItem.layoutList = deepClone(this.layoutComponentsList)

            this.$set(this.layoutMenuList, this.layoutMenuActive, deepClone(menuItem))
        },
        // handling Subsection dataupdate
        handleSubsectionUpdate(dataName, upData) {

            if (this.columnActiveIndex !== '') {
                return
            }
            if (!dataName) {
                return
            }
            try {
                if (dataName.includes('.')) {
                    const dataNameArr = dataName.split('.')
                    this.$set(this[dataNameArr[0]], `${dataNameArr[1]}`, upData)
                } else {
                    this.$set(this, `${dataName}`, upData)
                    // this[dataName] = upData
                }
            } catch (error) {
                console.log('handleSubsectionUpdate:', error);

            }
        },

        handleDragstart(index) {
            this.dragStarIndex = index
        },

        handleDragenter(e, index, dragType) {
            e.preventDefault();
            this.dragEnterIndex = index
            if (dragType === 'layoutComponent') {
                this.layoutComponentActive = index
            }
            debounce(() => {
                if (this.dragStarIndex !== index) {
                    if (dragType === 'layoutComponent') {
                        const source = this.layoutComponentsList[this.dragStarIndex]
                        if (source.componentType && source.componentType === 'table') {
                            source?.columnData?.forEach(item => {
                                item.columnkey = index
                            })
                        }

                        this.layoutComponentsList.splice(this.dragStarIndex, 1)
                        this.layoutComponentsList.splice(index, 0, source)
                    }
                    if (dragType === 'column') {
                        const source = this.columnForm.columnData[this.dragStarIndex]

                        this.columnForm.columnData.splice(this.dragStarIndex, 1)
                        this.columnForm.columnData.splice(index, 0, source)
                    }
                    if (dragType === 'customColumnBtn') {
                        const source = this.addColumnForm.btnList[this.dragStarIndex]

                        this.addColumnForm.btnList.splice(this.dragStarIndex, 1)
                        this.addColumnForm.btnList.splice(index, 0, source)
                    }
                    if (dragType === 'sortingRules') {
                        const source = this.dataSetForm.sortingRules[this.dragStarIndex]
                        this.dataSetForm.sortingRules.splice(this.dragStarIndex, 1)
                        this.dataSetForm.sortingRules.splice(index, 0, source)
                    }

                    this.dragStarIndex = index;
                }
            }, 100)()
        },

        handleDragover(e) {
            e.preventDefault();
        },

        handleSelectComponent(item, index = '') {
            // if (this.layoutComponentActive === index) return
            this.layoutComponentActive = index
            this.layoutComponentActiveType = item.componentType ?? ''
            this.columnActiveIndex = ''

            this.resetItemsConfig()
            this.resetAddColumnForm()

            if (item.componentType === 'table') {
                const { columnConfig, filterConfig, tableConfig, pagConfig } = item
                if (columnConfig) {
                    this.columnForm = deepClone(columnConfig)
                }
                if (filterConfig) {
                    this.dataSetForm = deepClone(filterConfig) // datasettings
                }
                if (tableConfig) {
                    this.tableStyleForm = deepClone(tableConfig)
                }
                if (pagConfig) {
                    this.paginationForm = deepClone(pagConfig)
                }
            }
            if (item.componentType === 'form') {
                const { columnConfig, formConfig, submitBtnConfig, eventSetConfig } = item
                if (columnConfig) {
                    this.columnForm = deepClone(columnConfig)
                }
                if (formConfig) {
                    this.formStyleForm = deepClone(formConfig)
                }
                if (submitBtnConfig) {
                    this.formSubmitBtnForm = deepClone(submitBtnConfig)
                }
                if (eventSetConfig) {
                    this.eventSettingForm = deepClone(eventSetConfig)
                }
            }
            if (item.componentType === 'btn') { }
            this.tabsOverallActiveName = 'first'
            this.setUpActiveName = 'first'
        },

        handleAddComponent(addType = '') {
            let addComponentObj = {
                name: '',
                componentType: addType
            }
            const addTypeList = ['table', 'form', 'btn']
            if (addTypeList.includes(addType)) {
                if (this.addAssembBtnDisabled()) return

                this.resetItemsConfig()

                this.tabsOverallActiveName = 'second'
                this.setUpActiveName = 'first'

                const currentItem = this.layoutComponentsList[this.layoutComponentActive]
                currentItem.componentType = addType

                this.$set(this.layoutComponentsList, this.layoutComponentActive, currentItem)
                this.layoutComponentActiveType = addType
                this.resetAddColumnForm()
            } else if (isNumber(addType) && Number(addType) < this.layoutComponentsList.length) {
                this.layoutComponentsList.splice(Number(addType), 0, addComponentObj)
            } else {
                this.layoutComponentsList.push(addComponentObj)
            }

            const menuItem = this.layoutMenuList[this.layoutMenuActive]
            menuItem.layoutList = deepClone(this.layoutComponentsList)

            this.$set(this.layoutMenuList, this.layoutMenuActive, deepClone(menuItem))
        },

        resetItemsConfig() {
            this.dragStarIndex = ''
            this.dragEnterIndex = ''


            this.columnForm = this.$options.data().columnForm
            this.dataSetForm = this.$options.data().dataSetForm // datasettings
            this.tableStyleForm = this.$options.data().tableStyleForm
            this.paginationForm = this.$options.data().paginationForm
            this.addColumnForm = this.$options.data().addColumnForm
            this.customColumnBtnForm = this.$options.data().customColumnBtnForm


            this.formStyleForm = this.$options.data().formStyleForm
            this.formItemTypeOptChildren = []
        },


        handleCodeView() { },

        handlePreview() { },

        handleRelease() { },


        handleEditLayoutName() {
            this.isEditLayoutName = true

            this.$nextTick(() => {
                this.$refs.inputLayoutName.focus()
            })
        },

        handleBlurLayoutName() {
            this.isEditLayoutName = false
        },


        handleAddMenu() {
            if (this.loadingAddMenu) return
            this.loadingAddMenu = true
            this.layoutMenuList.push({
                name: ncfST('Frontend.DynamicData.MenuValue', this.layoutMenuList.length + 1),
                isEditName: false,
                layoutList: []
            })
            this.loadingAddMenu = false
        },

        handleSwitchMenu(index) {
            this.layoutMenuActive = index
            this.layoutComponentActive = ''
            this.layoutComponentActiveType = ''
            this.columnActiveIndex = ''

            this.layoutComponentsList = this.layoutMenuList[index]?.layoutList ?? []

            this.tabsOverallActiveName = 'first'
            this.setUpActiveName = 'first'

            this.resetItemsConfig()
        },

        handleEditMenuName(item, index) {
            item.isEditName = true

            this.$nextTick(() => {
                // console.log('ref', this.$refs)
                this.$refs.inputMenuName[0].focus()
            })
        },

        handleBlurMenuName(item) {
            item.isEditName = false
        },




        renderHeader(createElement, { column, $index }) {
            return createElement(
                'div', {
                'class': ['thead-cell'],
                on: {
                    mousedown: ($event) => { this.handleTableHeaderMouseDown($event, column, $index) }
                }
            }, [

                createElement('a', column.label),

                // createElement('span', {
                //     'class': ['virtual']
                // })
            ])
        },

        handleTableHeaderMouseDown(e, column, columnIndex) {
            e.preventDefault();
            this.resetItemsConfig()
            this.layoutComponentActive = column.columnKey
            // column.columnKey
            const currentComponentItem = this.layoutComponentsList[column.columnKey]

            const selectColumnForm = currentComponentItem.columnConfig.columnData[columnIndex]

            this.$set(this, 'addColumnForm', deepClone(selectColumnForm))

            this.columnActiveIndex = columnIndex
            this.layoutComponentActiveType = selectColumnForm.property
            this.tabsOverallActiveName = 'second'
            this.handleSubsectionUpdate('setUpActiveName', 'first')
        },

        headerCellClassName({ row, column, columnIndex }) {
            if (this.layoutComponentActive === column.columnKey) {
                return this.columnActiveIndex === columnIndex ? 'column_active_th' : ''
            }
            return ''
        },

        cellClassName({ row, column, columnIndex }) {
            if (this.layoutComponentActive === column.columnKey) {
                return this.columnActiveIndex === columnIndex ? 'column_active_td' : ''
            }
            return ''
        },


        handleFormItemMouseDown(index, fIndex) {

            this.resetItemsConfig()
            this.layoutComponentActive = index
            this.columnActiveIndex = fIndex
            this.layoutComponentActiveType = 'formItem'

            const currentComponentItem = this.layoutComponentsList[index]

            const selectColumnForm = currentComponentItem.columnData[fIndex]

            this.$set(this, 'addColumnForm', deepClone(selectColumnForm))

            this.tabsOverallActiveName = 'second'
            this.handleSubsectionUpdate('setUpActiveName', 'first')
        },


        handleTabsLeave(activeName, oldActiveName) {

            // this.layoutComponentActiveType  ['customColumn','normalColumn']
            if (activeName === 'second' && !isNumber(this.layoutComponentActive)) {
                return false
            }
            return true
        },

        handleTabsClickOverall(tab, event) {
            // console.log(tab, event);
        },


        onConfirmAddColumn() {
            const copyAddColumnForm = deepClone(this.addColumnForm)

            if (copyAddColumnForm.property === 'customColumn') {
                copyAddColumnForm.btnList = []
            }
            this.columnForm.columnData.push(copyAddColumnForm)
            this.addColumnVisible = false
            this.resetAddColumnForm()
        },

        resetAddColumnForm() {

            if (this.layoutComponentActiveType === 'table') {
                this.addColumnForm = {
                    property: '',
                    name: '',
                    field: '',
                    displayContent: '',
                    dataType: '',
                    columnWidth: '',
                    alignment: '',
                    isSort: false,
                    isExport: false,
                    isEdit: false,
                    isDelete: false,
                }
            }

            if (this.layoutComponentActiveType === 'form') {
                this.addColumnForm = {
                    field: '',
                    formItemType: '',
                    type: '',
                    name: '',
                    displayContent: '',
                    columnWidth: 100,
                    optionDataType: '',
                    dataSheet: '',
                    optionData: [],
                    value: '',
                }
            }
        },

        handleFormItemTypeChange(val) {
            this.formItemTypeOptChildren = this.formItemOpt.find(item => {
                return item.value === val
            })?.children ?? []
            // 'checkbox' 'radio' 'select'

            if (['checkbox', 'radio', 'select'].includes(val)) {
                Object.assign(this.addColumnForm, {
                    optionData: []
                });
            } else if (this.addColumnForm.optionData) {
                delete this.addColumnForm.optionData
            }

            // timeSelect pickerOptions
        },


        handleColumnAllCheckedChange(val) {
            this.columnForm.columnData.forEach(item => {
                item.checked = val
            })
            this.dataSetForm.filterFieldList = val ? deepClone(this.columnForm.columnData) : []
            this.dataSetForm.filterFieldLen = val ? this.dataSetForm.filterFieldList.length : 0
        },

        handleColumnCheckedChange(val) {
            const isAllChecked = this.columnForm.columnData.every(item => {
                return item.checked
            })
            this.columnForm.allChecked = isAllChecked
            const filterFieldList = this.columnForm.columnData.filter(item => item.checked)
            this.dataSetForm.filterFieldList = deepClone(filterFieldList)
            this.dataSetForm.filterFieldLen = filterFieldList.length
        },


        handleAddFilterCondition() {
            this.dataSetForm.filterCriteria.push({
                id: this.dataSetForm.filterCriteriaLen + 1,
                field: '',
                symbol: '',
                condition: ''
            })
            this.dataSetForm.filterCriteriaLen += 1
        },

        handleDeleteFilterCondition(index) {
            this.dataSetForm.filterCriteria.splice(index, 1);
            this.dataSetForm.filterCriteriaLen -= 1
        },

        handleAddSortingRules() {
            this.dataSetForm.sortingRules.push({
                field: '',
                sort: ncfST('Frontend.DynamicData.Ascending')
            })
        },

        handleDeleteSortingRules(index) {
            this.dataSetForm.sortingRules.splice(index, 1);
        },


        handleFilterAllCheckedChange(val) {
            this.dataSetForm.filterFieldList.forEach(item => {
                item.checked = val
            })
            this.dataSetForm.filterFieldLen = val ? this.dataSetForm.filterFieldList.length : 0
        },

        handleFilterCheckedChange(val) {
            let checkedLen = 0
            const isAllChecked = this.dataSetForm.filterFieldList.every(item => {
                if (item.checked) {
                    checkedLen += 1
                }
                return item.checked
            })
            this.dataSetForm.allFilterChecked = isAllChecked
            this.dataSetForm.filterFieldLen = checkedLen
        },

        handlePaginationAllCheckedChange(val) {
            this.paginationForm.layout.forEach(item => {
                item.checked = val
            })
        },

        handlePaginationCheckedChange(val) {
            const isAllChecked = this.paginationForm.layout.every(item => {
                return item.checked
            })
            this.paginationForm.allCheckedLayout = isAllChecked
        },


        handleAddCustomColumnBtn() {
            this.addColumnForm.btnList.push({
                name: '',
                property: '',
                type: '',
                disable: false,
                enterID: false,
                customIDName: false,
                btnEvent: '',
                componentType: '',
                executionMethod: '',
                interactive: '',
                page: '',
                popupForm: {
                    popupTitleText: ncfST('Frontend.DynamicData.ConfirmDeletingThisRecord'),
                    popupCancelText: ncfST('Frontend.DynamicData.Cancel'),
                    popupConfirmText: ncfST('Frontend.DynamicData.Confirm'),
                    popupPromptContent: ncfST('Frontend.DynamicData.DeletedSuccessfullyAlternate'),
                    popupPromptOften: '1600', // ms
                    popupClosePage: ncfST('Frontend.DynamicData.CloseCurrentPage')
                }
            })
        },

        handleDeleteCustomColumnBtn(index) {
            this.addColumnForm.btnList.splice(index, 1);
        },


        customColumnBtnSelect(item) {
            this.layoutComponentActiveType = 'columnEditBtn'
            this.customColumnBtnForm = {
                ...item
            }
        },


        handleAddOptionData() {
            this.addColumnForm?.optionData?.push({
                label: "",
                value: ""
            })
        },

        handleDeleteOptionData(index) {
            this.addColumnForm?.optionData?.splice(index, 1);
        },

        handleSubmitBtnEdit(item) {
            this.layoutComponentActiveType = 'formSubmitBtn'
            if (item.submitBtnConfig) {
                this.formSubmitBtnForm = {
                    ...item.submitBtnConfig
                }
            }
            if (item.eventSetConfig) {
                this.eventSettingForm = {
                    ...item.eventSetConfig
                }
            }
        },

        // handleSwitchSubformstyle(field, value) {
        //     console.log(111, field, value)
        //     this.$set(this.sheetSettingForm, field, value);
        //     console.log(this.sheetSettingForm.size)
        // },

        // handleAddBtnList() {
        //     this.customSetForm.btnList.push({
        //         btntext: '',

        //     })
        // },

        // handleDeleteBtnList(index) {
        //     this.customSetForm.btnList.splice(index, 1);
        // },
    }
});
