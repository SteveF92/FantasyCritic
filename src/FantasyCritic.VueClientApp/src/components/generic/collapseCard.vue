<template>
  <b-card no-body class="mb-1">
    <b-card-header tag="header" class="p-1">
      <button v-b-toggle="accordionID" type="button" class="btn btn-secondary faq-button">
        <font-awesome-icon :icon="visible ? 'minus-circle' : 'plus-circle'" size="lg" transform="down-2" class="faq-icon" />
        <slot name="header"></slot>
      </button>
    </b-card-header>
    <b-collapse :id="accordionID" v-model="visible" @shown="$emit('shown')">
      <b-card-body>
        <slot name="body"></slot>
      </b-card-body>
    </b-collapse>
  </b-card>
</template>

<script lang="ts">
import { defineComponent, useId } from 'vue';

export default defineComponent({
  setup() {
    return { accordionID: `accordion-${useId()}` };
  },
  props: {
    defaultVisible: { type: Boolean }
  },
  emits: ['shown'],
  data() {
    return {
      visible: this.defaultVisible
    };
  },
  methods: {
    show() {
      this.visible = true;
    }
  }
});
</script>

<style scoped>
.faq-icon {
  float: left;
}

/* A bar across the card, not one of the site's buttons: block, so the icon floats to the left edge, in the
   question's own case, with Bootstrap's border back, and in the card's grey, which secondary buttons are lighter
   than. Two classes to outrank _site.scss's button.btn. */
.btn.faq-button {
  --bs-btn-bg: var(--bs-secondary);
  --bs-btn-border-color: var(--bs-secondary);
  --bs-btn-hover-bg: #313131;
  --bs-btn-hover-border-color: #2e2e2e;
  --bs-btn-active-bg: #2e2e2e;
  --bs-btn-active-border-color: #2c2c2c;
  --bs-btn-focus-shadow-rgb: 88, 88, 88;
  display: block;
  width: 100%;
  border: var(--bs-btn-border-width) solid var(--bs-btn-border-color);
  text-transform: none;
}

/* As in an alert: the body's padding is the space below its last paragraph or list. */
.card-body > :deep(:last-child) {
  margin-bottom: 0;
}
</style>
