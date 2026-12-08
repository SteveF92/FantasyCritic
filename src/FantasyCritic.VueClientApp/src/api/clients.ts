import {
  AccountClient,
  ActionRunnerClient,
  AdminClient,
  ApiException,
  CombinedDataClient,
  ConferenceClient,
  FactCheckerClient,
  GameClient,
  GeneralClient,
  JobManagerClient,
  LeagueClient,
  LeagueManagerClient,
  RoyaleClient,
  RoyaleGroupClient
} from './generated/FantasyCriticClients';

export { ApiException, RecentMasterGameChangeMode, RoyalePossibleMasterGamesReleaseFilter, SupportUserSearchKind } from './generated/FantasyCriticClients';
export type * from './generated/FantasyCriticClients';

const noAnswerStatus = 0;

const http = {
  async fetch(url: RequestInfo, init?: RequestInit): Promise<Response> {
    try {
      return await window.fetch(url, {
        credentials: 'include',
        ...init
      });
    } catch (error) {
      // No connection, or no answer. Fetch throws a TypeError, as a bug would, so callers couldn't tell the two apart.
      throw new ApiException(String(error), noAnswerStatus, '', {}, null);
    }
  }
};

export function isNoAnswer(error: unknown): boolean {
  return error instanceof ApiException && error.status === noAnswerStatus;
}

function createClient<T>(Client: new (baseUrl?: string, fetcher?: typeof http) => T): T {
  return new Client('', http);
}

export const accountClient = createClient(AccountClient);
export const actionRunnerClient = createClient(ActionRunnerClient);
export const adminClient = createClient(AdminClient);
export const combinedDataClient = createClient(CombinedDataClient);
export const conferenceClient = createClient(ConferenceClient);
export const factCheckerClient = createClient(FactCheckerClient);
export const gameClient = createClient(GameClient);
export const generalClient = createClient(GeneralClient);
export const jobManagerClient = createClient(JobManagerClient);
export const leagueClient = createClient(LeagueClient);
export const leagueManagerClient = createClient(LeagueManagerClient);
export const royaleClient = createClient(RoyaleClient);
export const royaleGroupClient = createClient(RoyaleGroupClient);
