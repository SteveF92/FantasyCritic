import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';
import { mount } from '@vue/test-utils';
import type { FantasyCriticUserViewModel, GameNewsViewModel, SingleGameNewsViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import GameNews from '@/components/shared/gameNews.vue';

function games(prefix: string, count: number): SingleGameNewsViewModel[] {
  return Array.from({ length: count }, (_, i) => {
    const day = String(i + 1).padStart(2, '0');
    return {
      masterGame: { gameName: `${prefix} ${day}` },
      gameName: `${prefix} ${day}`,
      estimatedReleaseDate: `2026-06-${day}`,
      maximumReleaseDate: `2026-06-${day}`,
      releaseDate: `2026-06-${day}`,
      leaguePublisherSets: [{ leagueID: 'l', year: 2026, leagueName: 'League', publisherID: 'p', publisherName: 'Publisher', counterPick: false }]
    } as unknown as SingleGameNewsViewModel;
  });
}

const gameNews: GameNewsViewModel = { upcomingGames: games('Upcoming', 25), recentGames: games('Recent', 12) };

function mountNews() {
  return mount(GameNews, {
    props: { gameNews, mode: 'user' },
    global: {
      stubs: {
        MasterGamePopover: { props: ['masterGame'], template: '<span>{{ masterGame.gameName }}</span>' },
        RouterLink: { template: '<a><slot /></a>' }
      }
    }
  });
}

function firstGame(wrapper: ReturnType<typeof mountNews>) {
  return wrapper.find('tbody tr td').text();
}

describe('gameNews', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    useAuthStore().userInfo = { roles: ['PlusUser'] } as unknown as FantasyCriticUserViewModel;
  });

  it('names the section by its heading, which follows the toggle', async () => {
    const wrapper = mountNews();
    const heading = wrapper.find(`#${wrapper.find('section').attributes('aria-labelledby')}`);
    expect(heading.text()).toBe('My Upcoming Releases');

    await wrapper.find('#recentReleasesToggle').trigger('change');
    expect(heading.text()).toBe('My Recent Releases');
  });

  it('goes back to the first page when switching between upcoming and recent', async () => {
    const wrapper = mountNews();
    await wrapper.findAll('button').find((button) => button.text() === '3')!.trigger('click');
    expect(firstGame(wrapper)).toBe('Upcoming 21');

    await wrapper.find('#recentReleasesToggle').trigger('change');
    expect(firstGame(wrapper)).toBe('Recent 12');
  });
});
