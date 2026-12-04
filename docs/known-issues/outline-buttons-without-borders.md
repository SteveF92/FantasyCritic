# Outline buttons without borders

Found 2026-12-03, in the client refresh's page pass (family 5, Home). Left for later.

## The problem

An outline button is meant to be its text inside a coloured border, but the site's buttons have no border:
`_site.scss` sets `border: none` on `a.btn`, `input.btn` and `button.btn:not(.nav-link)`. And
`_bootstrap-overrides.scss` keeps an outline button's text white until it's hovered. So an outline button is white
bold uppercase text on the page, with nothing to show it's a button until the pointer is over it. On a touch screen,
nothing shows it at all.

Home's quick actions were outline buttons and looked like plain text (Steve). Home's are filled buttons now.

Radio buttons in a button group (`b-form-radio-group buttons`) render as `label.btn`, which the rule doesn't match,
so they keep their borders: Most Desired Reviews' release date filter is fine.

## Where

Counted 2026-12-03. Find them with `outline-` in `src/FantasyCritic.VueClientApp/src`.

| File | Buttons |
|---|---|
| `components/leagueSettings/DraftCreationSettings.vue` | Remove Draft (`outline-danger`), + Add Another Draft (`outline-secondary`) |
| `pages/admin-support-tickets.vue` | Each matched user's button until it's chosen (`outline-primary`) |
| `pages/master-game-change-request.vue` | The OpenCritic and GG\| links (`outline-info`) |
| `pages/royale-group.vue` | Leave Group (`outline-danger`) |
