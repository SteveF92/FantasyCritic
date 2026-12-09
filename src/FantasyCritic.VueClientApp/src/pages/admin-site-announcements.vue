<template>
  <header class="page-header">
    <div>
      <h1>Site announcements</h1>
      <router-link :to="{ name: 'adminConsole' }"><span aria-hidden="true">←</span> Back to Admin Console</router-link>
    </div>
  </header>

  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <b-alert v-else-if="submit.isBusy" variant="info" :model-value="true">Request is processing...</b-alert>
  <b-alert v-else-if="jobAttempted" variant="success" :model-value="true">'{{ jobAttempted }}' successfully run.</b-alert>

  <section>
    <h2>{{ isEditing ? 'Edit announcement' : 'New announcement' }}</h2>
    <div class="row gx-2">
      <div class="mb-3 col-md-8">
        <label class="form-label" for="announcementTitle">Title</label>
        <input id="announcementTitle" ref="title" v-model="form.title" type="text" class="form-control" maxlength="255" />
      </div>
      <div class="mb-3 col-md-4">
        <label class="form-label" for="announcementTitleTag">Tag (optional)</label>
        <select id="announcementTitleTag" v-model="form.titleTag" class="form-select">
          <option value=""></option>
          <option v-for="tag in interLeagueStore.allTags" :key="tag.name" :value="tag.name">{{ tag.readableName }}</option>
        </select>
      </div>
    </div>
    <div class="mb-3">
      <label class="form-label" for="announcementBody">Body</label>
      <textarea id="announcementBody" v-model="form.body" class="form-control" rows="5" aria-describedby="announcementBodyHelp"></textarea>
      <div id="announcementBodyHelp" class="form-text">Plain text. Line breaks are preserved when the announcement is displayed.</div>
    </div>
    <div class="mb-3">
      <label class="form-label" for="announcementPostedAt">Posted at (in your local time zone)</label>
      <input id="announcementPostedAt" v-model="form.postedAt" type="datetime-local" class="form-control" aria-describedby="announcementPostedAtHelp" />
      <div id="announcementPostedAtHelp" class="form-text">Announcements are shown newest first. Leave blank on a new announcement to use the current time. An edited announcement needs one.</div>
    </div>
    <div class="row gx-2">
      <div class="mb-3 col-md-8">
        <label class="form-label" for="announcementLinkAddress">Link address (optional)</label>
        <input id="announcementLinkAddress" v-model="form.linkAddress" type="text" class="form-control" />
      </div>
      <div class="mb-3 col-md-4">
        <label class="form-label" for="announcementLinkLabel">Link label (optional)</label>
        <input id="announcementLinkLabel" v-model="form.linkLabel" type="text" class="form-control" maxlength="255" />
      </div>
    </div>
    <div class="button-row">
      <b-button v-if="isEditing" variant="primary" :disabled="!formIsValid || submit.isBusy" @click="saveEdit">Save changes</b-button>
      <b-button v-else variant="success" :disabled="!formIsValid || submit.isBusy" @click="createAnnouncement">Post announcement</b-button>
      <b-button v-if="isEditing" variant="secondary" :disabled="submit.isBusy" @click="clearForm">Cancel</b-button>
    </div>
  </section>

  <section class="mt-5">
    <h2>Posted announcements</h2>
    <b-button variant="info" class="mb-3" :disabled="load.isBusy || submit.isBusy" @click="refreshAnnouncements">Refresh</b-button>
    <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
    <loadingSpinner v-if="!announcements && load.isBusy"></loadingSpinner>
    <p v-else-if="announcements && !announcements.length" class="text-body-secondary">No announcements have been posted yet.</p>
    <b-table v-else-if="announcements" :items="announcements" :fields="announcementFields" primary-key="id" striped bordered responsive>
      <template #cell(postedAt)="row">{{ formatDateTime(row.item.postedAt) }}</template>
      <template #cell(link)="row">
        <b-link v-if="row.item.linkAddress" :href="row.item.linkAddress" target="_blank" rel="noopener">{{ row.item.linkLabel || row.item.linkAddress }}</b-link>
      </template>
      <template #cell(actions)="row">
        <div class="button-row">
          <b-button variant="primary" size="sm" class="position-relative" :disabled="submit.isBusy" @click="startEdit(row.item)">
            Edit
            <span class="visually-hidden">{{ row.item.title }}</span>
          </b-button>
          <b-button variant="danger" size="sm" class="position-relative" :disabled="submit.isBusy" @click="confirmDelete(row.item)">
            Delete
            <span class="visually-hidden">{{ row.item.title }}</span>
          </b-button>
        </div>
      </template>
    </b-table>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { TableField } from 'bootstrap-vue-next';
import { DateTime } from 'luxon';

import { adminClient, type CreateSiteAnnouncementRequest, type DeleteSiteAnnouncementRequest, type EditSiteAnnouncementRequest, type SiteAnnouncementViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { useConfirm } from '@/utilities/confirm';
import { formatDateTime } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'adminSiteAnnouncements',
  meta: {
    title: 'Site Announcements',
    adminOnly: true
  }
});

interface AnnouncementForm {
  title: string;
  //The name of the tag whose badge is drawn around its word in the title. Empty when not set.
  titleTag: string;
  body: string;
  //The datetime-local input's value, in the browser's zone. Empty when not set.
  postedAt: string;
  linkAddress: string;
  linkLabel: string;
}

interface AdminSiteAnnouncementsData {
  jobAttempted: string;
  announcements: SiteAnnouncementViewModel[] | null;
  editingAnnouncementID: string | null;
  form: AnnouncementForm;
}

function emptyForm(): AnnouncementForm {
  return {
    title: '',
    titleTag: '',
    body: '',
    postedAt: '',
    linkAddress: '',
    linkLabel: ''
  };
}

export default defineComponent({
  components: {
    LoadingSpinner
  },
  setup() {
    const announcementFields: TableField<SiteAnnouncementViewModel>[] = [
      { key: 'title', label: 'Title', thClass: 'bg-primary' },
      { key: 'postedAt', label: 'Posted', thClass: 'bg-primary' },
      { key: 'link', label: 'Link', thClass: 'bg-primary' },
      { key: 'actions', label: 'Action', thClass: 'bg-primary' }
    ];

    return { confirm: useConfirm(), interLeagueStore: useInterLeagueStore(), announcementFields, load: useRequest(), submit: useRequest() };
  },
  data(): AdminSiteAnnouncementsData {
    return {
      jobAttempted: '',
      announcements: null,
      editingAnnouncementID: null,
      form: emptyForm()
    };
  },
  computed: {
    isEditing(): boolean {
      return !!this.editingAnnouncementID;
    },
    //A new announcement without a time is posted now. An edit keeps its time unless it's changed, so it needs one.
    formIsValid(): boolean {
      return !!this.form.title.trim() && !!this.form.body.trim() && (!this.isEditing || !!this.form.postedAt);
    }
  },
  async created() {
    await this.fetchAnnouncements();
  },
  methods: {
    formatDateTime,
    clearForm(): void {
      this.submit.reset();
      this.editingAnnouncementID = null;
      this.form = emptyForm();
    },
    startEdit(announcement: SiteAnnouncementViewModel): void {
      this.jobAttempted = '';
      this.submit.reset();
      this.editingAnnouncementID = announcement.id;
      this.form = {
        title: announcement.title,
        titleTag: announcement.titleTag ?? '',
        body: announcement.body,
        postedAt: DateTime.fromISO(announcement.postedAt).toFormat("yyyy-MM-dd'T'HH:mm"),
        linkAddress: announcement.linkAddress ?? '',
        linkLabel: announcement.linkLabel ?? ''
      };
      (this.$refs.title as HTMLInputElement | undefined)?.focus({ preventScroll: true });
      window.scrollTo({ top: 0, behavior: 'smooth' });
    },
    async fetchAnnouncements(): Promise<boolean> {
      const result = await this.load.makeRequest(() => adminClient.getSiteAnnouncements(), 'Something went wrong when loading the site announcements.');
      if (!result.ok) {
        return false;
      }

      this.announcements = result.value;
      return true;
    },
    async refreshAnnouncements(): Promise<void> {
      this.jobAttempted = '';
      this.submit.reset();
      const loaded = await this.fetchAnnouncements();
      if (loaded) {
        this.jobAttempted = 'Get site announcements';
      }
    },
    async createAnnouncement(): Promise<void> {
      if (!this.formIsValid) {
        return;
      }

      const request: CreateSiteAnnouncementRequest = {
        title: this.form.title,
        titleTag: this.form.titleTag,
        body: this.form.body,
        postedAt: this.form.postedAt ? new Date(this.form.postedAt).toISOString() : undefined,
        linkAddress: this.form.linkAddress,
        linkLabel: this.form.linkLabel
      };

      this.jobAttempted = '';
      const result = await this.submit.makeRequest(() => adminClient.createSiteAnnouncement(request), 'Something went wrong when creating the site announcement.');
      if (result.ok) {
        this.jobAttempted = 'Create site announcement';
        this.clearForm();
        await this.fetchAnnouncements();
      }
    },
    async saveEdit(): Promise<void> {
      if (!this.formIsValid || !this.editingAnnouncementID) {
        return;
      }

      const request: EditSiteAnnouncementRequest = {
        announcementID: this.editingAnnouncementID,
        title: this.form.title,
        titleTag: this.form.titleTag,
        body: this.form.body,
        postedAt: new Date(this.form.postedAt).toISOString(),
        linkAddress: this.form.linkAddress,
        linkLabel: this.form.linkLabel
      };

      const result = await this.submit.makeRequest(() => adminClient.editSiteAnnouncement(request), 'Something went wrong when editing the site announcement.');
      if (result.ok) {
        this.jobAttempted = 'Edit site announcement';
        this.clearForm();
        await this.fetchAnnouncements();
      }
    },
    async confirmDelete(announcement: SiteAnnouncementViewModel): Promise<void> {
      const confirmed = await this.confirm(`Are you sure you want to delete '${announcement.title}'? It will no longer show on the site or in the RSS feed.`, {
        title: 'Delete Announcement',
        okTitle: 'Delete',
        okVariant: 'danger',
        cancelTitle: 'Cancel'
      });
      if (!confirmed) {
        return;
      }

      const request: DeleteSiteAnnouncementRequest = {
        announcementID: announcement.id
      };

      this.jobAttempted = '';
      const result = await this.submit.makeRequest(() => adminClient.deleteSiteAnnouncement(request), 'Something went wrong when deleting the site announcement.');
      if (result.ok) {
        this.jobAttempted = 'Delete site announcement';
        if (this.editingAnnouncementID === announcement.id) {
          this.clearForm();
        }
        await this.fetchAnnouncements();
      }
    }
  }
});
</script>
