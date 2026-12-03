<template>
  <footer class="footer bg-dark">
    <div class="container">
      <div class="row justify-content-between">
        <div class="col-auto px-0 footer-logo">
          <img src="@/assets/logo-white.png" alt="" />
        </div>
        <ul class="col-auto px-0 list-unstyled mb-0" role="list">
          <li>
            <router-link :to="{ name: 'howtoplay' }" title="How To Play">
              <font-awesome-icon icon="book-open" size="lg" fixed-width />
              <span>How to Play</span>
            </router-link>
          </li>
          <li>
            <router-link :to="{ name: 'games' }" title="Games">
              <font-awesome-icon icon="gamepad" size="lg" fixed-width />
              <span>Games</span>
            </router-link>
          </li>
          <li>
            <router-link :to="{ name: 'faq' }" title="FAQ">
              <font-awesome-icon icon="question-circle" size="lg" fixed-width />
              <span>FAQ</span>
            </router-link>
          </li>
          <li>
            <router-link :to="{ name: 'about' }" title="About">
              <font-awesome-icon icon="info-circle" size="lg" fixed-width />
              <span>About</span>
            </router-link>
          </li>
          <li>
            <router-link :to="{ name: 'discordBot' }" title="Discord Bot">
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
            <router-link :to="{ name: 'fantasyCriticPlus' }" title="Fantasy Critic Plus">
              <img class="fc-plus-nav" src="@/assets/plus.svg" alt="" />
              <span>Fantasy Critic Plus</span>
            </router-link>
          </li>
        </ul>
        <ul class="col-auto px-0 list-unstyled mb-0" role="list">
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
    </div>
  </footer>
</template>

<style scoped>
.footer {
  line-height: 30px;
  padding-top: 10px;
  height: 240px;
}

.fc-plus-nav {
  height: 24px;
  padding-bottom: 3px;
  padding-left: 2px;
  margin-right: 5px;
}

@media only screen and (max-width: 575.98px) {
  .footer-logo {
    display: none;
  }
}
</style>
