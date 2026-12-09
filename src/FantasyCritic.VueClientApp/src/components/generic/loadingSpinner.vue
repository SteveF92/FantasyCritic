<template>
  <div class="loading-spinner text-primary" role="status">
    <font-awesome-icon icon="circle-notch" size="5x" spin />
    <span class="visually-hidden">Loading</span>
  </div>
</template>

<style scoped>
/* Not Bootstrap's d-flex, whose !important would beat the display: none of a caller's v-show. */
.loading-spinner {
  display: flex;
  justify-content: center;
}
</style>
