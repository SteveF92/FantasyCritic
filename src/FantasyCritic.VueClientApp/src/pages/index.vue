<template>
  <section class="row">
    <div class="col-lg-10 offset-lg-1">
      <div class="row">
        <div class="col-md-5 offset-md-1 d-flex flex-column justify-content-center align-items-center">
          <div>
            <h1 class="shadowed">
              Fantasy Football...
              <br />
              for video games!
            </h1>
            <p class="shadowed">Fantasy Critic is a game where you get to play as your own "fantasy" video game publisher. It's your job to choose the best reviewing games to publish!</p>
          </div>
        </div>
        <div class="col-md-6 registration-area">
          <div class="registration-box shadowed">
            <h2>Registration is free!</h2>
            <b-button variant="primary" href="/Account/Register" class="px-3 py-2">
              <span>Sign up</span>
              <font-awesome-icon class="ms-1" icon="user-plus" />
            </b-button>
          </div>
        </div>
      </div>
    </div>
  </section>

  <section class="row bg-secondary">
    <div class="col-md-5 offset-md-1 text-center">
      <h2>Play free forever!</h2>
    </div>
    <div class="col-md-6">
      <p class="welcome-message">
        Fantasy Critic is like fantasy football...but for video games! You and several friends will create your own virtual video game “Publishers”, and then you will assemble a roster of the games
        you believe will review the best. Similar to fantasy football, the players will alternate picking games in a snake draft style to start the year. At the end of the year, the winner is the team
        with the best lineup of video games based on scores from
        <a href="https://opencritic.com/" target="_blank">
          opencritic.com
          <font-awesome-icon icon="external-link-alt" size="sm" class="me-0" /> </a
        >.
      </p>
    </div>
  </section>

  <section class="row bg-secondary mt-4">
    <div class="col-md-5 offset-md-1 d-flex justify-content-center">
      <img class="critic-royale-logo" src="@/assets/critic-royale-logo.svg" alt="" />
    </div>
    <div class="col-md-6 welcome-message">
      <h2 class="text-center">Critics Royale!</h2>
      <p>
        Don't have a league to join? Want to start playing in the middle of the year? Our "Critics Royale" mode is structured similar to Daily Fantasy Sports, allowing you to compete on your own
        against the entire site for a leaderboard position. Instead of drafting, you're given a 'budget' which you use to select your games. Your goal is to spend that money wisely and put together
        the best lineup of games that you can.
      </p>
    </div>
  </section>

  <section class="row justify-content-center">
    <div class="col-xl-4 offset-xl-1 col-lg-5 offset-lg-1 computer-image-area">
      <img src="@/assets/monitor-mock.png" class="computer-image" alt="" />
    </div>
    <div class="col-lg-5 get-started-area">
      <h2>How to get Started</h2>

      <ol class="list-unstyled mb-0" role="list">
        <li class="starting-step">
          <font-awesome-layers class="fa-4x">
            <font-awesome-icon :icon="['far', 'circle']" />
            <font-awesome-icon icon="trophy" transform="shrink-8" class="text-primary" />
          </font-awesome-layers>
          <div class="starting-step-text">
            <span class="step-number-text">Step 1:</span>
            <br />
            <span>Create a League</span>
          </div>
        </li>
        <li class="starting-step">
          <font-awesome-layers class="fa-4x">
            <font-awesome-icon :icon="['far', 'circle']" />
            <font-awesome-icon icon="user-friends" transform="shrink-9" class="text-primary" />
          </font-awesome-layers>
          <div class="starting-step-text">
            <span class="step-number-text">Step 2:</span>
            <br />
            <span>Invite your friends</span>
          </div>
        </li>
        <li class="starting-step">
          <font-awesome-layers class="fa-4x">
            <font-awesome-icon :icon="['far', 'circle']" />
            <font-awesome-icon icon="list-ol" transform="shrink-8" class="text-primary" />
          </font-awesome-layers>
          <div class="starting-step-text">
            <span class="step-number-text">Step 3:</span>
            <br />
            <span>Draft your roster</span>
          </div>
        </li>
      </ol>
    </div>
  </section>

  <section class="row">
    <div class="col-lg-10 offset-lg-1 features-area bg-secondary">
      <h2 class="text-center">Features and Highlights</h2>
      <ul class="row list-unstyled mb-0" role="list">
        <li class="col-md-6">
          <div class="feature-highlight shadowed">
            <font-awesome-layers class="fa-4x">
              <font-awesome-icon :icon="['far', 'circle']" />
              <font-awesome-icon icon="user-friends" transform="shrink-9" class="text-primary" />
            </font-awesome-layers>
            <span class="feature-description">Compete with your friends</span>
          </div>
        </li>
        <li class="col-md-6">
          <div class="feature-highlight shadowed">
            <font-awesome-layers class="fa-4x">
              <font-awesome-icon :icon="['far', 'circle']" />
              <font-awesome-icon icon="list-ol" transform="shrink-8" class="text-primary" />
            </font-awesome-layers>
            <span class="feature-description">Assemble your dream team</span>
          </div>
        </li>
        <li class="col-md-6">
          <div class="feature-highlight shadowed">
            <font-awesome-layers class="fa-4x">
              <font-awesome-icon :icon="['far', 'circle']" />
              <font-awesome-icon icon="crown" transform="shrink-8" class="text-primary" />
            </font-awesome-layers>
            <span class="feature-description">Claim the crown</span>
          </div>
        </li>
        <li class="col-md-6">
          <div class="feature-highlight shadowed">
            <font-awesome-layers class="fa-4x">
              <font-awesome-icon :icon="['far', 'circle']" />
              <font-awesome-icon icon="money-bill-alt" transform="shrink-8" class="text-primary" />
              <font-awesome-icon icon="slash" transform="shrink-6" />
            </font-awesome-layers>
            <span class="feature-description">Totally free</span>
          </div>
        </li>
      </ul>
    </div>
  </section>

  <section class="row">
    <div class="col-10 offset-1">
      <h2>Frequently Asked Questions</h2>
      <div class="full-welcome">
        <homeFaq />
        <div class="alert alert-secondary">
          <div class="d-flex">
            <div class="me-auto p-2">More Questions?</div>
            <b-button class="px-3 py-2" variant="primary" :to="{ name: 'faq' }">View our FAQ Page</b-button>
          </div>
        </div>
      </div>
      <div class="minimal-welcome">
        <div class="alert alert-secondary">
          <b-button class="px-3 py-2" variant="primary" :to="{ name: 'faq' }">View our FAQ Page</b-button>
        </div>
      </div>
    </div>
  </section>

  <section>
    <div class="row">
      <div class="col-lg-10 offset-lg-1">
        <h2>So far we have...</h2>
      </div>
    </div>
    <div class="row bg-secondary">
      <div class="col-lg-10 offset-lg-1">
        <siteCounts />
      </div>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';

import HomeFaq from '@/components/info/homeFAQ.vue';
import SiteCounts from '@/components/info/siteCounts.vue';

definePage({
  name: 'welcome',
  meta: {
    title: 'Welcome',
    isPublic: true,
    publicOnly: true,
    fullWidth: true
  }
});

export default defineComponent({
  components: {
    HomeFaq,
    SiteCounts
  }
});
</script>

<style scoped>
@media only screen and (max-width: 679px) {
  .full-welcome {
    display: none;
  }
}

@media only screen and (min-width: 680px) {
  .minimal-welcome {
    display: none;
  }
}

@media only screen and (max-width: 992px) {
  .computer-image-area {
    display: none;
  }
}

.registration-area {
  padding-top: 35px;
  padding-bottom: 35px;
  display: flex;
  flex-direction: column;
  align-items: center;
}

.registration-box {
  width: 100%;
  max-width: 500px;
}

.welcome-message {
  max-width: 700px;
}

.computer-image-area {
  text-align: center;
}

.computer-image {
  margin-top: 10px;
  margin-bottom: 10px;
}

.get-started-area {
  margin-top: 20px;
  display: flex;
  flex-direction: column;
  align-items: center;
}

.starting-step {
  display: flex;
  flex-direction: row;
  margin-bottom: 25px;
}

.starting-step-text {
  margin-left: 10px;
}

.step-number-text {
  font-weight: bold;
  text-transform: uppercase;
  font-family: monospace;
  font-size: 17px;
}

.features-area {
  padding-bottom: 15px;
}

.feature-highlight {
  margin: 2px;
  display: flex;
  align-items: center;
}

.feature-description {
  font-weight: bold;
  padding-left: 7px;
}

.critic-royale-logo {
  height: 250px;
  margin: 10px;
}
</style>
