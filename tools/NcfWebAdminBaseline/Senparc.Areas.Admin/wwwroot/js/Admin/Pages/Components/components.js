Vue.component('sidebar-item', {
    name: 'sidebar-item',
    template: `         <!--最里面一层-->
                      <template v-if="!hasChildren">
                            <el-menu-item :index="item.index" :data-menu-index="item.index" @click="link(item)">
                                  <template slot='title'>
                                        <i v-if="item.icon" :class="''+item.icon"></i>
                                        <i v-if="!item.icon" class="el-icon-s-help"></i>
                                        <span>{{item.menuName}}</span>
                                  </template>
                            </el-menu-item>
                        </template>
                        <template v-else-if="shouldDrillDown">
                            <el-menu-item :index="item.index" :data-menu-index="item.index" @click="openChildren(item)">
                                  <template slot='title'>
                                        <i v-if="item.icon" :class="''+item.icon"></i>
                                        <i v-if="!item.icon" class="el-icon-s-help"></i>
                                        <span>{{item.menuName}}</span>
                                        <i class="el-icon-arrow-right admin-nav-drill-icon"></i>
                                  </template>
                            </el-menu-item>
                        </template>
                        <!--递归-->
                        <el-submenu v-else :index="item.index" :data-menu-index="item.index">
                            <template slot='title'>
                                <i v-if="item.icon" :class="''+item.icon"></i>
                                <i v-if="!item.icon" class="el-icon-s-help"></i>
                                <span >{{item.menuName}}</span>
                            </template>
                                <sidebar-item
                                    v-for="child in item.children"
                                    :key="child.id"
                                    :is-nest="true"
                                    :item="child"
                                    :drilldown="drilldown || item.isXncfModule"
                                    class="nest-menu"
                                  />
                        </el-submenu>
`,
    data() {
        return {
        };
    },
    props: {
        item: {
            type: Object,
            required: true
        },
        drilldown: {
            type: Boolean,
            default: false
        }
    },
    computed: {
        hasChildren() {
            return !!(this.item && this.item.children && this.item.children.length);
        },
        shouldDrillDown() {
            return this.hasChildren && this.drilldown;
        }
    },
    methods: {
        link(item) {
            if (!item.url) return;
            console.debug('[NCF][AdminTabs] 菜单打开', item.menuName, item.url);
            if (window.ncfOpenAdminPage && window.ncfOpenAdminPage(item.url, item.menuName, item.id)) {
                return;
            }
            window.location.href = item.url;
        },
        openChildren(item) {
            if (window.ncfEnterAdminMenu) {
                window.ncfEnterAdminMenu(item.id);
                return;
            }
            Store.commit('setNavigationPath', Store.state.navMenu.navigationPath.concat([String(item.id)]));
        }
    }
});

//https://panjiachen.github.io/vue-element-admin-site/zh/feature/component/pagination.html#%E4%BD%BF%E7%94%A8%E6%96%B9%E5%BC%8F
Vue.component('pagination', {
    template: `
  <!-- 分页组件 -->
  <div :class="{'hidden':hidden}" class="pagination-container">
    <el-pagination
      :background="background"
      :current-page.sync="currentPage"
      :page-size.sync="pageSize"
      :layout="layout"
      :page-sizes="pageSizes"
      :total="total"
      v-bind="$attrs"
      @size-change="handleSizeChange"
      @current-change="handleCurrentChange"
    />
  </div>`,
    name: 'pagination',
    props: {
        total: {
            required: true,
            type: Number
        },
        page: {
            type: Number,
            default: 1
        },
        limit: {
            type: Number,
            default: 20
        },
        pageSizes: {
            type: Array,
            default() {
                return [10, 20, 30, 50];
            }
        },
        layout: {
            type: String,
            default: "total, sizes, prev, pager, next, jumper"
        },
        background: {
            type: Boolean,
            default: true
        },
        autoScroll: {
            type: Boolean,
            default: true
        },
        hidden: {
            type: Boolean,
            default: false
        }
    },
    computed: {

        currentPage: {
            get() {
                return this.page;
            },
            set(val) {
                this.$emit("update:page", val);
            }
        },
        pageSize: {
            get() {
                return this.limit;
            },
            set(val) {
                this.$emit("update:limit", val);
            }
        }
    },
    methods: {
        handleSizeChange(val) {
            this.$emit("pagination", { page: this.currentPage, limit: val });
            if (this.autoScroll) {
                scrollTo(0, 800);
            }
        },
        handleCurrentChange(val) {
            this.$emit("pagination", { page: val, limit: this.pageSize });
            if (this.autoScroll) {
                scrollTo(0, 800);
            }
        }
    }
});