<template>
  <div class="save-bar">
    <slot></slot>
  </div>
</template>

<style scoped>
/* A form's save button and errors, at the bottom of the window however long the form is. */
.save-bar {
  position: sticky;
  bottom: 0;
  z-index: 10;
  padding: 1rem 0;
  background-color: rgb(var(--bs-dark-rgb));
}
</style>
