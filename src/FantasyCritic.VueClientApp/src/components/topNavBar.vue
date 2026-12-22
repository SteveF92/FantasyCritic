<template>
  <header ref="header">
    <b-navbar toggleable="md" variant="dark" class="main-nav">
      <b-navbar-brand :to="{ name: 'welcome' }">
        <img class="logo" :src="isPlusUser ? '/images/horizontal-logo-plus.svg' : '/images/horizontal-logo.svg'" alt="Fantasy Critic" />
      </b-navbar-brand>

      <b-navbar-toggle target="nav-collapse"></b-navbar-toggle>

      <b-collapse id="nav-collapse" is-nav>
        <b-navbar-nav>
          <b-nav-item :to="{ name: 'howtoplay' }">
            <font-awesome-icon class="topnav-icon" icon="book-open" size="lg" fixed-width />
            <span class="full-nav">How to Play</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'criticsRoyale' }">
            <img class="royale-icon topnav-icon" src="@/assets/critics-royale-top-nav.svg" alt="" />
            <span class="full-nav">Royale</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'games' }">
            <font-awesome-icon class="topnav-icon" icon="gamepad" size="lg" fixed-width />
            <span class="full-nav">Games</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'faq' }">
            <font-awesome-icon class="topnav-icon" icon="question-circle" size="lg" fixed-width />
            <span class="full-nav">FAQ</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'about' }">
            <font-awesome-icon class="topnav-icon" icon="info-circle" size="lg" fixed-width />
            <span class="full-nav">About</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'discordBot' }">
            <font-awesome-icon :icon="['fab', 'discord']" size="lg" class="topnav-icon" fixed-width />
            <span class="full-nav">Discord Bot</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'contact' }">
            <font-awesome-icon class="topnav-icon" icon="envelope" size="lg" fixed-width />
            <span class="full-nav">Contact</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'community' }">
            <font-awesome-icon class="topnav-icon" icon="users" size="lg" fixed-width />
            <span class="full-nav">Community</span>
          </b-nav-item>

          <b-nav-item href="https://store.fantasycritic.games" target="_blank">
            <font-awesome-icon class="topnav-icon" icon="cart-shopping" size="lg" fixed-width />
            <span class="full-nav">Store</span>
          </b-nav-item>

          <b-nav-item :to="{ name: 'fantasyCriticPlus' }">
            <img class="fc-plus-icon topnav-icon" src="@/assets/plus.svg" alt="" />
            <span class="full-nav">Plus</span>
          </b-nav-item>
        </b-navbar-nav>

        <b-navbar-nav v-if="userInfoLoaded" class="ms-auto user-dropdown">
          <b-nav-item href="https://patreon.com/fantasycritic" target="_blank">
            <font-awesome-icon :icon="['fab', 'patreon']" size="lg" class="patreon-icon" fixed-width />
            <span class="brand-text">Patreon</span>
          </b-nav-item>
          <b-nav-item href="https://discord.gg/dNa7DD3" target="_blank">
            <font-awesome-icon :icon="['fab', 'discord']" size="lg" class="discord-icon" fixed-width />
            <span class="brand-text">Discord</span>
          </b-nav-item>

          <b-nav-item-dropdown v-if="isAuth && userInfo" placement="bottom-end">
            <template #button-content>
              <span class="user-text">{{ userInfo.displayName }}</span>
            </template>
            <b-dropdown-item href="/Account/Manage">Manage Account</b-dropdown-item>
            <b-dropdown-item href="/Account/Logout">Log Off</b-dropdown-item>
          </b-nav-item-dropdown>
          <template v-else>
            <li class="d-flex mb-2 mb-md-0 me-md-2">
              <b-button variant="info" href="/Account/Login" class="flex-grow-1">
                <span>Log In</span>
                <font-awesome-icon class="topnav-button-icon ms-1" icon="sign-in-alt" />
              </b-button>
            </li>
            <li class="d-flex">
              <b-button variant="primary" href="/Account/Register" class="flex-grow-1">
                <span>Sign Up</span>
                <font-awesome-icon class="topnav-button-icon ms-1" icon="user-plus" />
              </b-button>
            </li>
          </template>
        </b-navbar-nav>
      </b-collapse>
    </b-navbar>
  </header>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useAuthStore } from '@/store/authStore';

export default defineComponent({
  setup() {
    // What watches the nav's height. Not reactive: nothing renders from it.
    const watchers: { headerResize: ResizeObserver | null } = { headerResize: null };
    return { watchers };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser', 'userInfoLoaded', 'isAuth', 'userInfo'])
  },
  // From lg up the nav stays at the window's top. Its height, as --top-nav-height on the page, is how far what else
  // sticks to the top, and what a link scrolls to, stays below it.
  mounted() {
    this.watchers.headerResize = new ResizeObserver((entries) => {
      document.documentElement.style.setProperty('--top-nav-height', `${entries[0].borderBoxSize[0].blockSize}px`);
    });
    this.watchers.headerResize.observe(this.$refs.header as HTMLElement);
  },
  beforeUnmount() {
    this.watchers.headerResize?.disconnect();
  }
});
</script>

<style scoped>
/* Stays at the window's top where the sidebar sits beside the page, so the page scrolls under it. On smaller screens
   it scrolls away, leaving the room to the page. Bootstrap's sticky-top layer: over the page and its dropdowns' menus,
   under the sheet, modals, popovers, tooltips and toasts. */
@media (min-width: 992px) {
  header {
    position: sticky;
    top: 0;
    z-index: 1020;
  }
}

.main-nav {
  padding-right: var(--scrollbar-space);
  padding-top: 0;
  padding-bottom: 0;
}

.main-nav :deep(.container-fluid) {
  padding-left: 1rem;
  padding-right: 1rem;
}

.navbar-brand {
  margin-right: 3px;
}

.logo {
  height: 47px;
}

.topnav-icon,
.full-nav,
.brand-text,
.user-text {
  color: var(--bs-primary);
}

.royale-icon {
  height: 27px;
  padding-bottom: 3px;
  margin-right: 1px;
}

.fc-plus-icon {
  height: 27px;
  padding-bottom: 3px;
  margin-right: 5px;
}

.main-nav :deep(.nav-link:not(.dropdown-toggle)) {
  padding-left: 6px !important;
  padding-right: 6px !important;
}

@media only screen and (max-width: 767.98px) {
  .user-dropdown {
    padding-bottom: 10px;
  }
}

/* Only the emblem, the logo's first 46px. */
@media only screen and (min-width: 768px) and (max-width: 1200px) {
  .logo {
    width: 46px;
    object-fit: cover;
    object-position: left;
  }
}

@media only screen and (max-width: 1500px) {
  .topnav-button-icon {
    display: none;
  }
}

@media screen and (min-width: 1001px) and (max-width: 1460px) {
  .topnav-icon {
    display: none;
  }
}

/* Bootstrap's visually-hidden, so a link that shows only its icon is still named by its text. */
@media only screen and (min-width: 768px) and (max-width: 1000px) {
  .full-nav {
    position: absolute !important;
    width: 1px !important;
    height: 1px !important;
    padding: 0 !important;
    margin: -1px !important;
    overflow: hidden !important;
    clip: rect(0, 0, 0, 0) !important;
    white-space: nowrap !important;
    border: 0 !important;
  }
}

@media only screen and (min-width: 768px) {
  .brand-text {
    position: absolute !important;
    width: 1px !important;
    height: 1px !important;
    padding: 0 !important;
    margin: -1px !important;
    overflow: hidden !important;
    clip: rect(0, 0, 0, 0) !important;
    white-space: nowrap !important;
    border: 0 !important;
  }
}
</style>
