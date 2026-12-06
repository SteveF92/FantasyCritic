<template>
  <responsiveModal id="tag-overrides-modal" title="Tag Overrides" no-footer>
    <div v-if="requiredLeagueYear.tagOverrides.length === 0" class="alert alert-info">There are no tag overrides for this league.</div>

    <table v-else class="table table-bordered table-striped">
      <thead>
        <tr class="bg-primary">
          <th scope="col">Game</th>
          <th scope="col">Tags</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="tagOverride in requiredLeagueYear.tagOverrides" :key="tagOverride.masterGame.masterGameID">
          <td>
            <masterGamePopover :master-game="tagOverride.masterGame"></masterGamePopover>
          </td>
          <td>
            <div class="d-flex flex-wrap gap-1">
              <masterGameTagBadge v-for="tag in tagOverride.tags" :key="tag" :tag-name="tag"></masterGameTagBadge>
            </div>
          </td>
        </tr>
      </tbody>
    </table>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

export default defineComponent({
  components: {
    MasterGamePopover,
    MasterGameTagBadge,
    ResponsiveModal
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  }
});
</script>
