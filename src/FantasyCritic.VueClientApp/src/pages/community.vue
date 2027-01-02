<template>
  <header class="page-header">
    <h1>Community</h1>
  </header>
  <div class="text-well">
    <section>
      <h2>
        <a href="https://discord.gg/dNa7DD3" target="_blank">
          <font-awesome-icon :icon="['fab', 'discord']" size="lg" class="discord-icon" />
          Join our Discord Server!
        </a>
      </h2>
      <p>The Discord is the primary home for the Fantasy Critic community. We have channels for:</p>
      <ul>
        <li>Finding a league</li>
        <li>Rating each other's game lineups</li>
        <li>Debating what tags a game should have</li>
        <li>Tech Support</li>
        <li>Discussing new features</li>
        <li>...and more</li>
      </ul>
    </section>
    <section>
      <h2>
        <a href="https://www.reddit.com/r/fantasycritic/" target="_blank">
          <font-awesome-icon :icon="['fab', 'reddit']" size="lg" class="reddit-icon" />
          r/fantasycritic
        </a>
      </h2>
      <p>
        The subreddit admittedly doesn't see as much traffic as it used to, as it's been largely supplanted by our Discord. However, it may still be where you want to go if you want to post something
        very detailed like a feature proposal. I do still check it, but you'll get a faster response from both myself and the community on our Discord.
      </p>
    </section>

    <section class="row topic-break">
      <div class="col-xl-6">
        <h2>Hype Factor</h2>
        <p>
          Hype Factor is a monthly Fantasy Critic podcast hosted by
          <a href="https://bsky.app/profile/jon32.bsky.social">Jon32</a>
          and
          <a href="https://bsky.app/profile/marcusoneill79.bsky.social">Marcus O'Neill</a>. In each episode, they breakdown the year's releases, discuss the news and predict review scores - all
          through a Fantasy Critic lens.
        </p>
        <p>
          While Hype Factor is not an "official" Fantasy Critic podcast and I, Steve Fallon, have no editorial control over it, I can confidently say that these two have a great grasp on the gaming
          world and Fantasy Critic strategy. If you are looking for a place to start when looking to get more engaged with Fantasy Critic throughout the year, this is where I would start.
        </p>

        <p>
          Hype Factor can be found on most podcast platforms, including
          <a href="https://open.spotify.com/show/1hMMij30x9CNbToeHm2q06">Spotify</a>
          and
          <a href="https://podcasts.apple.com/us/podcast/hype-factor-a-fantasy-critic-podcast/id1784246680">Apple Podcasts</a>.
        </p>
      </div>
      <div class="col-xl-6 d-flex justify-content-center">
        <b-img src="/images/hype-factor-logo.png" fluid alt="Hype Factor Logo" class="fixed-image"></b-img>
      </div>
    </section>

    <section class="row topic-break">
      <div class="col-xl-6">
        <h2>Draft Guides</h2>
        <p>
          A few members of the Discord have created draft guides for the 2027 season. Both guides are <em>extremely</em> in depth. Again, I, Steve Fallon, cannot guarantee the accuracy of these
          guides, but I will say that they are worth your time and consideration.
        </p>
        <ul>
          <li>
            <a href="/documents/HikarW's 2027 FantasyCritic Draft Guide.pdf" target="_blank" rel="noopener">HikarW's 2027 FantasyCritic Draft Guide</a>
          </li>
          <li>
            <a href="/documents/On the Clock 2027 - A Fantasy Critic Draft Guide.pdf" target="_blank" rel="noopener">On the Clock 2027 - A Fantasy Critic Draft Guide by Sol, Jesse, and Cade</a>
            <ul>
              <li>
                The creators of this guide have also created an interactive cheat sheet you can use as you do your drafts.
                <a href="/documents/On The Clock 2027 Cheat Sheet.pdf" target="_blank" rel="noopener">Download the interactive cheat sheet.</a>
              </li>
            </ul>
          </li>
        </ul>
        <p>2027 is HikarW's second year making this guide. The 2026 guide is <a href="/documents/HikarW's 2026 FantasyCritic Draft Guide.pdf" target="_blank" rel="noopener">here.</a></p>
      </div>
      <div class="col-xl-6 d-flex flex-wrap justify-content-center align-items-center gap-4">
        <a href="/images/2027_FantasyCritic_Draft_Cheat_Sheet.png" target="_blank" rel="noopener">
          <b-img src="/images/2027_FantasyCritic_Draft_Cheat_Sheet.png" fluid alt="HikarW's 2027 Fantasy Critic Cheat Sheet" class="fixed-image"></b-img>
        </a>
        <a href="/images/On_The_Clock_2027_Cheat_Sheet.png" target="_blank" rel="noopener">
          <b-img src="/images/On_The_Clock_2027_Cheat_Sheet.png" fluid alt="On the Clock 2027 Fantasy Critic Cheat Sheet" class="fixed-image"></b-img>
        </a>
      </div>
    </section>

    <section class="topic-break">
      <h2>Your creations!</h2>
      <p>Have you made something Fantasy Critic related that you think deserves a spot here? Send me a message and maybe I'll add it.</p>
    </section>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

definePage({
  name: 'community',
  meta: {
    title: 'Community',
    isPublic: true
  }
});

export default defineComponent({});
</script>

<style scoped>
.fixed-image {
  max-width: 300px;
  max-height: 300px;
}
</style>
