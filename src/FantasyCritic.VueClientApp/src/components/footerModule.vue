<template>
  <footer class="footer bg-dark">
    <!-- The logo, then the site's own pages in two columns, then the community links set apart. On a phone the logo is
         left out, and the two lists sit side by side. -->
    <div class="footer-columns">
      <img class="footer-logo" src="@/assets/logo-white.png" alt="" />
      <ul class="list-unstyled mb-0 footer-site-links" role="list">
        <li>
          <router-link :to="{ name: 'howtoplay' }">
            <font-awesome-icon icon="book-open" size="lg" fixed-width />
            <span>How to Play</span>
          </router-link>
        </li>
        <li>
          <router-link :to="{ name: 'games' }">
            <font-awesome-icon icon="gamepad" size="lg" fixed-width />
            <span>Games</span>
          </router-link>
        </li>
        <li>
          <router-link :to="{ name: 'faq' }">
            <font-awesome-icon icon="question-circle" size="lg" fixed-width />
            <span>FAQ</span>
          </router-link>
        </li>
        <li>
          <router-link :to="{ name: 'about' }">
            <font-awesome-icon icon="info-circle" size="lg" fixed-width />
            <span>About</span>
          </router-link>
        </li>
        <li>
          <router-link :to="{ name: 'discordBot' }">
            <font-awesome-icon :icon="['fab', 'discord']" size="lg" fixed-width />
            <span>Discord Bot</span>
          </router-link>
        </li>
        <li>
          <a href="https://store.fantasycritic.games" target="_blank">
            <font-awesome-icon icon="cart-shopping" size="lg" fixed-width />
            <span>Store</span>
          </a>
        </li>
        <li>
          <router-link :to="{ name: 'fantasyCriticPlus' }">
            <img class="fc-plus-nav" src="@/assets/plus.svg" alt="" />
            <span>Fantasy Critic Plus</span>
          </router-link>
        </li>
      </ul>
      <ul class="list-unstyled mb-0 footer-community-links" role="list">
        <li>
          <a href="https://patreon.com/fantasycritic" target="_blank">
            <font-awesome-icon :icon="['fab', 'patreon']" size="lg" class="patreon-icon" fixed-width />
            <span>Patreon</span>
          </a>
        </li>
        <li>
          <a href="https://www.reddit.com/r/fantasycritic/" target="_blank">
            <font-awesome-icon :icon="['fab', 'reddit']" size="lg" class="reddit-icon" fixed-width />
            <span>r/fantasycritic</span>
          </a>
        </li>
        <li>
          <a href="https://discord.gg/dNa7DD3" target="_blank">
            <font-awesome-icon :icon="['fab', 'discord']" size="lg" class="discord-icon" fixed-width />
            <span>Discord</span>
          </a>
        </li>
        <li>
          <a href="https://github.com/SteveF92/FantasyCritic" target="_blank">
            <font-awesome-icon :icon="['fab', 'github']" size="lg" class="github-icon" fixed-width />
            <span>GitHub</span>
          </a>
        </li>
      </ul>
    </div>
  </footer>
</template>

<style scoped>
.footer {
  line-height: 30px;
  padding: 2rem var(--scrollbar-space) 2rem 0;
}

.footer-columns {
  display: grid;
  grid-template-columns: 1fr 1fr;
  grid-template-areas: 'site community';
  gap: 1.5rem 1rem;
  max-width: 1200px;
  margin: 0 auto;
  padding: 0 30px;
}

.footer-logo {
  display: none;
  grid-area: logo;
}

.footer-site-links {
  grid-area: site;
}

.footer-community-links {
  grid-area: community;
}

/* The icon and its words as one, with a set space between */
.footer-columns a {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
}

.fc-plus-nav {
  height: 24px;
  padding-bottom: 3px;
  padding-left: 2px;
  margin-right: 1px;
}

/* From md: logo, the site's pages in two columns, then the community links behind a faint line */
@media (min-width: 768px) {
  .footer-columns {
    grid-template-columns: auto auto auto;
    grid-template-areas: 'logo site community';
    justify-content: space-between;
    align-items: center;
    gap: 2rem;
  }

  .footer-logo {
    display: block;
    height: 140px;
  }

  .footer-site-links {
    display: grid;
    grid-template-columns: repeat(2, max-content);
    grid-auto-flow: column;
    grid-template-rows: repeat(4, auto);
    column-gap: 3rem;
  }

  .footer-community-links {
    padding-left: 2rem;
    border-left: 1px solid rgba(255, 255, 255, 0.15);
  }
}
</style>
