<template>
  <responsiveModal id="manager-edit-publishers-form" ref="modal" size="lg" title="Edit Publishers" no-footer @show="clearData">
    <div class="alert alert-warning">Warning! This feature is intended to fix mistakes and other exceptional circumstances. In general, managers should not be editing Publisher details.</div>
    <form @submit.prevent="makeEditRequest">
      <div class="mb-3">
        <label for="editPublisher" class="form-label">Publisher to Edit</label>
        <b-form-select id="editPublisher" v-model="publisherID" :disabled="submit.isBusy" @update:model-value="selectPublisher()">
          <option v-for="publisher in requiredLeagueYear.publishers" :key="publisher.publisherID" :value="publisher.publisherID">
            {{ publisher.publisherName }}
          </option>
        </b-form-select>
      </div>
      <template v-if="editPublisher">
        <div class="mb-3">
          <label for="newPublisherName" class="form-label">Publisher Name</label>
          <input id="newPublisherName" v-model="newPublisherName" type="text" maxlength="100" class="form-control" />
        </div>
        <div class="mb-3">
          <label for="newBudget" class="form-label">Budget</label>
          <ValidationField v-slot="{ errors }" :model-value="newBudget" name="newBudget" label="Budget" :rules="`required|integer|min_value:0|max_value:${Math.max(100, editPublisher.budget)}`">
            <input id="newBudget" v-model="newBudget" type="number" class="form-control" aria-describedby="newBudget-error" />
            <span id="newBudget-error" class="text-danger">{{ errors[0] }}</span>
          </ValidationField>
        </div>
        <div class="drop-fields mb-3">
          <div v-if="editPublisher.willReleaseDroppableGames > 0">
            <label for="newWillReleaseGamesDropped" class="form-label">Will Release Games Dropped</label>
            <ValidationField
              v-slot="{ errors }"
              :model-value="newWillReleaseGamesDropped"
              name="newWillReleaseGamesDropped"
              label="Will Release Games Dropped"
              :rules="gamesDroppedRules(editPublisher.willReleaseGamesDropped, editPublisher.willReleaseDroppableGames)">
              <input id="newWillReleaseGamesDropped" v-model="newWillReleaseGamesDropped" type="number" class="form-control" aria-describedby="newWillReleaseGamesDropped-error" />
              <span id="newWillReleaseGamesDropped-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
          <div v-if="editPublisher.willNotReleaseDroppableGames > 0">
            <label for="newWillNotReleaseGamesDropped" class="form-label">Will Not Release Games Dropped</label>
            <ValidationField
              v-slot="{ errors }"
              :model-value="newWillNotReleaseGamesDropped"
              name="newWillNotReleaseGamesDropped"
              label="Will Not Release Games Dropped"
              :rules="gamesDroppedRules(editPublisher.willNotReleaseGamesDropped, editPublisher.willNotReleaseDroppableGames)">
              <input id="newWillNotReleaseGamesDropped" v-model="newWillNotReleaseGamesDropped" type="number" class="form-control" aria-describedby="newWillNotReleaseGamesDropped-error" />
              <span id="newWillNotReleaseGamesDropped-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
          <div v-if="editPublisher.unrestrictedReleaseStatusDroppableGames > 0">
            <label for="newUnrestrictedReleaseStatusGamesDropped" class="form-label">"Any Unreleased" Games Dropped</label>
            <ValidationField
              v-slot="{ errors }"
              :model-value="newUnrestrictedReleaseStatusGamesDropped"
              name="newUnrestrictedReleaseStatusGamesDropped"
              label='"Any Unreleased" Games Dropped'
              :rules="gamesDroppedRules(editPublisher.unrestrictedReleaseStatusGamesDropped, editPublisher.unrestrictedReleaseStatusDroppableGames)">
              <input
                id="newUnrestrictedReleaseStatusGamesDropped"
                v-model="newUnrestrictedReleaseStatusGamesDropped"
                type="number"
                class="form-control"
                aria-describedby="newUnrestrictedReleaseStatusGamesDropped-error" />
              <span id="newUnrestrictedReleaseStatusGamesDropped-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
          <div>
            <label for="newSuperDropsAvailable" class="form-label">Super Drops Available</label>
            <ValidationField v-slot="{ errors }" :model-value="newSuperDropsAvailable" name="newSuperDropsAvailable" label="Super Drops Available" rules="required|integer|min_value:0">
              <input id="newSuperDropsAvailable" v-model="newSuperDropsAvailable" type="number" class="form-control" aria-describedby="newSuperDropsAvailable-error" />
              <span id="newSuperDropsAvailable-error" class="text-danger">{{ errors[0] }}</span>
            </ValidationField>
          </div>
        </div>

        <b-button type="submit" variant="primary" class="w-100" :disabled="!canEdit">Edit Publisher</b-button>
      </template>
    </form>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type PublisherEditRequest, type PublisherViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import { useRequest } from '@/composables/useRequest';
import { useValidationForm } from '@/validation';

interface ManagerEditPublishersFormData {
  publisherID: string | null;
  newPublisherName: string;
  // A number input's v-model gives '' when the box is empty.
  newBudget: number | '';
  newWillReleaseGamesDropped: number | '';
  newWillNotReleaseGamesDropped: number | '';
  newUnrestrictedReleaseStatusGamesDropped: number | '';
  newSuperDropsAvailable: number | '';
}

export default defineComponent({
  components: {
    ResponsiveModal
  },
  setup() {
    const { meta: formMeta } = useValidationForm();
    return { formMeta, submit: useRequest() };
  },
  data(): ManagerEditPublishersFormData {
    return {
      publisherID: null,
      newPublisherName: '',
      newBudget: 0,
      newWillReleaseGamesDropped: 0,
      newWillNotReleaseGamesDropped: 0,
      newUnrestrictedReleaseStatusGamesDropped: 0,
      newSuperDropsAvailable: 0
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    editPublisher(): PublisherViewModel | null {
      return this.requiredLeagueYear.publishers.find((x) => x.publisherID === this.publisherID) ?? null;
    },
    somethingChanged(): boolean {
      const publisher = this.editPublisher;
      return (
        !!publisher &&
        (this.newPublisherName.trim() !== publisher.publisherName ||
          this.newBudget !== publisher.budget ||
          this.newWillReleaseGamesDropped !== publisher.willReleaseGamesDropped ||
          this.newWillNotReleaseGamesDropped !== publisher.willNotReleaseGamesDropped ||
          this.newUnrestrictedReleaseStatusGamesDropped !== publisher.unrestrictedReleaseStatusGamesDropped ||
          this.newSuperDropsAvailable !== publisher.superDropsAvailable)
      );
    },
    canEdit(): boolean {
      return this.somethingChanged && this.newPublisherName.trim().length > 0 && this.formMeta.valid && !this.submit.isBusy;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    // No minimum: some managers go below 0 to give a publisher more drops than the league's limit. A count already over
    // the limit can stay, as when the limit was lowered later.
    gamesDroppedRules(currentlyDropped: number, limit: number): string {
      return `required|integer|max_value:${Math.max(limit, currentlyDropped)}`;
    },
    selectPublisher(): void {
      this.submit.reset();
      const publisher = this.editPublisher;
      if (!publisher) {
        return;
      }

      this.newPublisherName = publisher.publisherName;
      this.newBudget = publisher.budget;
      this.newWillReleaseGamesDropped = publisher.willReleaseGamesDropped;
      this.newWillNotReleaseGamesDropped = publisher.willNotReleaseGamesDropped;
      this.newUnrestrictedReleaseStatusGamesDropped = publisher.unrestrictedReleaseStatusGamesDropped;
      this.newSuperDropsAvailable = publisher.superDropsAvailable;
    },
    async makeEditRequest(): Promise<void> {
      if (!this.editPublisher || !this.canEdit) {
        return;
      }

      const request: PublisherEditRequest = {
        publisherID: this.editPublisher.publisherID,
        publisherName: this.newPublisherName.trim(),
        budget: Number(this.newBudget),
        unrestrictedReleaseStatusGamesDropped: Number(this.newUnrestrictedReleaseStatusGamesDropped),
        willNotReleaseGamesDropped: Number(this.newWillNotReleaseGamesDropped),
        willReleaseGamesDropped: Number(this.newWillReleaseGamesDropped),
        superDropsAvailable: Number(this.newSuperDropsAvailable)
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.editPublisher(request), 'Something went wrong when editing the publisher.');
      if (!result.ok) {
        return;
      }

      (this.$refs.modal as InstanceType<typeof ResponsiveModal> | undefined)?.hide();
      await this.notifyAction('Publisher has been edited.');
    },
    clearData(): void {
      this.publisherID = null;
      this.submit.reset();
    }
  }
});
</script>

<style scoped>
.drop-fields {
  display: grid;
  grid-template-columns: 1fr 1fr;
  column-gap: 1rem;
}

/* Each field's label, box and error share their rows with the field beside it, so the boxes line up when a label wraps. */
.drop-fields > div {
  display: grid;
  grid-row: span 3;
  grid-template-rows: subgrid;
}

.drop-fields > div:nth-child(n + 3) {
  margin-top: 1rem;
}

.drop-fields label {
  align-self: end;
}
</style>
