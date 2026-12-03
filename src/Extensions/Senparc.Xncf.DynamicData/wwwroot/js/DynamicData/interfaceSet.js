var app = new Vue({
    el: "#app",
    data() {
        return {
            devHost: 'http://pr-felixj.frp.senparc.com',
            elSize: 'medium',

            layoutList: [],
            listTotal:0,
            queryList: {
                page: 1,
                size:10
            }
        };
    },
    computed: {
    },
    watch: {
        //'isExtend': {
        //    handler: function (val, oldVal) {
        //    },
        //    immediate: true,
        //    //deep:true
        //}
    },
    created() {
        this.getListData()
    },
    mounted() {

    },
    beforeDestroy() {

    },
    methods: {
        // get layoutList data
        getListData() {

            const simulationData = []
            for (let i = 0; i < 10; i++) {
                simulationData.push({
                    id: i + 1,
                    thumbnail: '',
                    name: ncfST('Frontend.DynamicData.ThisIsTheLayoutName'),
                    description: ncfST('Frontend.DynamicData.BindDataTableOneBindDataTableTwoBindDataTableThree'),
                    state: i % 2 ? 1 : 2,
                    operationVisible: false
                })
            }
            this.layoutList = simulationData
            this.listTotal = simulationData.length
            // todo invokeinterface
        },

        getStateClass(val) {
            let valFormatt = val ? val.toString() : val
            let className = ''
            switch (valFormatt) {
                case '1':
                    className = 'stateColor-green'
                    break
                case '2':
                    className = 'stateColor-grey'
                    break
            }
            return className
        },

        getStateText(val) {
            let valFormatt = val ? val.toString() : val
            let text = ''
            switch (valFormatt) {
                case '1':
                        text = ncfST('Frontend.DynamicData.Enabled')
                    break
                case '2':
                        text = ncfST('Frontend.DynamicData.DisabledAlternate')
                    break
            }
            return text
        },

        createLayout() {

            window.location.assign('/Admin/DynamicData/LayoutSet')
        },

        copyLayout(item) {
            if (!item) return
            item.operationVisible = false
            // todo invokeinterface

            this.$prompt(ncfST('Frontend.DynamicData.LayoutName'), ncfST('Frontend.DynamicData.CopyLayout'), {
                confirmButtonText: ncfST('Frontend.DynamicData.Confirm'),
                cancelButtonText: ncfST('Frontend.DynamicData.Cancel'),
                inputPattern: /^(?!\s*$).+/,
                inputErrorMessage: ncfST('Frontend.DynamicData.LayoutNameIsIncorrect')
            }).then(({ value }) => {
                this.$message({
                    type: 'success',
                    message: ncfST('Frontend.DynamicData.YourLayoutNameIs') + ' ' + value
                });
            }).catch(() => {
                //this.$message({
                //    type: 'info',

                //});
            });
        },

        viewLayout(item) {
            if (!item) return
            item.operationVisible = false
            // todo invokeinterface

            window.location.assign('/Admin/DynamicData/LayoutSet')
        },

        deleteLayout(item) {
            if (!item) return
            item.operationVisible = false
            // todo invokeinterface
        }
    }
});
