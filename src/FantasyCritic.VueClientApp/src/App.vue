<template>
  <BApp :defaults="bootstrapDefaults">
    <div id="vue-app">
      <a href="#main-content" class="skip-link btn btn-primary visually-hidden-focusable" @click.prevent="skipToContent">Skip to content</a>
      <topNavbar class="slides-with-modal" />
      <!-- Down to the footer on a short page, the row and main with it, so a page can fill the space. -->
      <div class="page-container container-fluid flex-grow-1 d-flex flex-column">
        <div class="row flex-grow-1">
          <main id="main-content" ref="main" class="main-content slides-with-modal" :class="$route.meta.fullWidth ? 'col-12' : 'col-md-10 offset-md-1'" tabindex="-1">
            <!-- The first page waits for the site's own data and the user's, so if either fails there's no page. -->
            <b-alert v-if="navigationFailed && $route.matched.length === 0" variant="danger" :model-value="true"
              >Could not connect to the Fantasy Critic server. You should refresh the page, and if that doesn't work, come to the Discord to check on the status.</b-alert
            >
            <router-view></router-view>
          </main>
        </div>
      </div>
      <footerModule class="slides-with-modal" />
      <toastHost />
    </div>
  </BApp>
</template>

<script lang="ts">
import { defineComponent, ref } from 'vue';
import { useRouter } from 'vue-router';
import type { BAppProps } from 'bootstrap-vue-next';

import { defaultTableComparer } from '@/globalFunctions';
import FooterModule from '@/components/footerModule.vue';
import ToastHost from '@/components/toastHost.vue';
import TopNavbar from '@/components/topNavBar.vue';

export default defineComponent({
  setup() {
    const bootstrapDefaults: BAppProps['defaults'] = {
      // Bootstrap-Vue 2 tables toggled between ascending and descending. bootstrap-vue-next clears the sort on a third click unless mustSort is set.
      // Bootstrap 4 dropped dropdown menus 0.125rem below their toggle; bootstrap-vue-next positions them with no gap.
      BTable: { mustSort: true, sortCompare: defaultTableComparer },
      BDropdown: { offset: 2 },
      // Unchecking a checkbox sets its model to undefined by default, and JSON leaves that out of a request.
      BFormCheckbox: { uncheckedValue: false },
      // A form group's description is a small by default, which sits inline; Bootstrap 5's .form-text is meant for a block.
      BFormText: { tag: 'div' }
    };

    const navigationFailed = ref(false);
    useRouter().onError((error) => {
      navigationFailed.value = true;
      console.error(error);
    });

    return { bootstrapDefaults, navigationFailed };
  },
  methods: {
    skipToContent() {
      (this.$refs.main as HTMLElement).focus();
    }
  },
  components: {
    TopNavbar,
    FooterModule,
    ToastHost
  }
});
</script>

<style scoped>
#vue-app {
  display: flex;
  flex-direction: column;
  /* The small viewport, so a short page's footer is on screen with a phone's address bar showing. */
  min-height: 100svh;
}

.page-container {
  padding-right: calc(var(--bs-gutter-x) * 0.5 + var(--scrollbar-space));
}

.skip-link {
  position: absolute;
  top: 0.5rem;
  left: 0.5rem;
  z-index: 1100;
}

main:focus {
  outline: none;
}
</style>
