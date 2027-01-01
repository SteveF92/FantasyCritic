<template>
  <header class="page-header">
    <h1>Frequently Asked Questions</h1>
  </header>

  <section>
    <h2>Contents</h2>
    <ul>
      <li><a href="#general">General</a></li>
      <li><a href="#league-creation">League Creation</a></li>
      <li><a href="#conferences">Conferences</a></li>
      <li><a href="#drafting">Drafting</a></li>
      <li><a href="#bidding-system">Bidding System</a></li>
      <li><a href="#dropping-games">Dropping Games</a></li>
      <li><a href="#trades">Trades</a></li>
      <li><a href="#scoring">Scoring</a></li>
      <li><a href="#eligibility">Eligibility</a></li>
      <li><a href="#winning">Winning</a></li>
    </ul>
  </section>

  <section class="topic-break">
    <h2 id="general">General</h2>
    <collapseCard>
      <template #header>Something about the site is broken!</template>
      <template #body>
        <p>
          The best option is to open an issue on
          <a href="https://github.com/SteveF92/FantasyCritic" target="_blank">
            GitHub
            <font-awesome-icon icon="external-link-alt" size="sm" class="me-0" /> </a
          >, or post on our Discord in the #tech-support channel. If it's an issue with your account, I recommend emailing me or sending a Discord DM.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Something goes wrong when I try to confirm my email address.</template>
      <template #body>
        <p>This is a lot rarer than it used to be, but it does happen. Here are a few things to try:</p>
        <ol>
          <li>
            First, make sure that your email isn't already confirmed. Sometimes it works without showing the right message. Check your account page by clicking on your user name in the top right
            corner of the page.
          </li>
          <li>Try pressing CTRL+F5 when you are on the site and then clicking the link in the email again.</li>
          <li>Try an incognito window.</li>
          <li>Login first then try clicking the link.</li>
          <li>Logout first then try clicking the link.</li>
          <li>Try resending the email by clicking on "Manage Account" in the dropdown that comes up when you click your username in the top right, and using that link.</li>
          <li>Try a combination of these things.</li>
          <li>If all else fails, contact me.</li>
        </ol>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do support tickets work?</template>
      <template #body>
        <p>
          This is a new feature I've added to simplify the process of helping users with their account/league issues. To open a support ticket, click on "Manage Account" in the dropdown that comes up
          when you click your username in the top right, and then click on "Support Ticket". You will be given a "verification code". This code is used to verify that you are the owner of the account
          when you contact me via email or Discord, which I still recommend you do for extended back and forth communication.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How can I follow updates for the site?</template>
      <template #body>
        <p>
          The site has an announcements feature now! You'll see all the critical updates there. You can even follow us with RSS! If you want even more detailed news, the best place to go is our
          <a href="https://discord.gg/dNa7DD3" target="_blank">
            Discord Server
            <font-awesome-icon icon="external-link-alt" size="sm" class="me-0" /> </a
          >.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Why should I play FantasyCritic?</template>
      <template #body><p>It’s a great catalyst for discussing video games with your friends, and gets everyone invested in checking out the year’s best video games.</p></template>
    </collapseCard>
    <collapseCard>
      <template #header>Does this cost money?</template>
      <template #body>
        <p>
          Fantasy Critic is free to use. However, if you are able to, we would love it if you would support us on Patreon. Doing so will get you access to special rewards, including
          <router-link :to="{ name: 'fantasyCriticPlus' }">Fantasy Critic Plus.</router-link>
        </p>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="league-creation">League Creation</h2>
    <collapseCard>
      <template #header>How many players can be in a league?</template>
      <template #body><p>Anywhere from 2 to 20. Somewhere between 4 and 10 is probably optimal, and I'd be apprehensive about going over 14, but you can do it.</p></template>
    </collapseCard>
    <collapseCard>
      <template #header>How long does a league last?</template>
      <template #body>
        <p>
          Each calendar year is one “game” of Fantasy Critic. Everyone starts fresh with a new roster at the start of each new year, but you are free to keep playing in the same league with the same
          people year after year.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What does the league manager do?</template>
      <template #body>
        <p>Similar to fantasy football, the league manager is in charge of inviting players, deciding on the settings for the league, and making administrative decisions throughout the year.</p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What settings can be chosen by the league manager?</template>
      <template #body>
        <ul>
          <li>Amount of games per team.</li>
          <li>How many games to draft vs how many games to leave as mid-year pickups.</li>
          <li>Number of counter picks to draft per team.</li>
          <li>Whether or not to allow dropping games during the year.</li>
          <li>What games are eligible to be chosen (more on this below).</li>
          <li>Plus a few other settings.</li>
        </ul>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How many games should I allow per team?</template>
      <template #body>
        <p>
          The league creation page will guide you through this. The answer will vary depending on how many people will be in your league and your players' familiarity with the site and games as a
          whole.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>The site says I need to create a "Publisher", what does that mean?</template>
      <template #body>
        <p>
          So the "backstory" of Fantasy Critic is that you are the CEO of a video game publisher, and you need to decide which games currently in development are worth publishing. Your "Publisher" is
          just your "team" name. It's just a flavor thing. You can make it something serious or a big joke. Doesn't matter at all.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What is a 'public league'?</template>
      <template #body>
        <p>
          If you set your league to public, you allow people who are not in the league to view it. It's also added to a list of all public leagues for ease of finding popular public leagues. However,
          you still need an invite to join a public league. This setting only affects who can view a league, not who can join it.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What is a 'test league'?</template>
      <template #body>
        <p>
          Test leagues function exactly the same as normal leagues, except they don't affect the overall stats for games in the system, such as hype factor. This is to prevent people from manipulating
          the stats.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>My league was set to a test league and it won't let me change it back!</template>
      <template #body>
        <p>
          League Managers can set a league as test league whenever they want, but cannot change a test league into a regular league. You will need to contact me if you want me to change your league.
          If I suspect that a league doesn't represent an honest effort by at least two separate people, I reserve the right to set it as a test league.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do I delete a league?</template>
      <template #body>
        <p>
          As of now, you'll need to contact us. Renaming your league to something like "delete me!" and sending me your league ID (it's what appears after 'league/' and before '/{year}' in the URL)
          helps.
        </p>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="conferences" class="mt-4">Conferences</h2>
    <collapseCard>
      <template #header>What are conferences?</template>
      <template #body>
        <p>
          Conferences are intended for large groups that do not fit into one league. If you have a group of, say, 50 people, there has not been a good way for you to play Fantasy Critic until now.
          With conferences, you can split your group into separate leagues, but keep those leagues linked together. This allows you to see cross-league standings, makes management easier, and more.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Are there requirements to use conferences?</template>
      <template #body>
        <p>
          The conference manager must be a
          <router-link :to="{ name: 'fantasyCriticPlus' }">Fantasy Critic Plus</router-link>
          user, which is a Patreon tier. Everyone else in the conference can be a regular user.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do I get started with conferences?</template>
      <template #body>
        <p>
          After creating a conference, you will create the Primary League, with all the settings that entails. By default, you will be the manager of this league. From there, there are a few steps to
          take:
        </p>
        <ol>
          <li>Invite more players to your conference.</li>
          <li>Create more leagues with settings copied from the Primary League.</li>
          <li>Assign players to the various leagues.</li>
        </ol>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Who manages the leagues in the conference?</template>
      <template #body>
        <p>Any user in the conference can manage any league in the conference, even if they are not in that specific league. So there are a few reasonable options:</p>
        <ul>
          <li>The conference manager manages and plays in the Primary League, and assigns chosen conference members to manage the other leagues.</li>
          <li>The conference manager manages all leagues and plays in all of them.</li>
          <li>The conference manager manages all leagues, but only plays in one of them (probably the Primary League).</li>
          <li>The conference manager doesn't play in or manage any leagues, just oversees things.</li>
        </ul>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What happens if a league manager decides to break agreed upon conference rules?</template>
      <template #body>
        <p>
          At the technical level, the league managers still have full control over the leagues, such as changing rules, adding/removing games and players, etc. However, when a league is a part of a
          conference, the conference manager always has the ability to take league manager powers away from a player and make a different player from the conference the new league manager. Hopefully
          this feature is very rarely used, but it is there in case it is needed.
        </p>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="drafting">Drafting</h2>
    <collapseCard>
      <template #header>How does the draft work?</template>
      <template #body>
        <p>
          Your league will decide on the order that the teams will draft in. Then the league manager will decide when to begin the draft. Once it has started, the teams will choose games in the order
          that was chosen, snake style, until all teams have filled all of their draft game slots.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What's a snake draft?</template>
      <template #body>
        <p>A snake draft means that the person who goes last in a round of drafting, goes first in the next round. So with 4 teams the first 9 games would go Team A, B, C, D, D, C, B, A, A.</p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do I change the draft order?</template>
      <template #body>
        <p>Once all players have created their publishers, the option to "Edit Draft Order" will appear for the league manager. You can manually set an order or click the "randomize" button.</p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>During the draft, is there a time limit to picking games for each player?</template>
      <template #body>
        <p>
          No, but leagues are encouraged to set a time to do their draft and have all players committed to completing it in one sitting. Even better, have all players in the same room or on a group
          video chat, to facilitate discussion of the games being selected.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Am I picking games from a list or can I pick anything?</template>
      <template #body>
        <p>
          Both, actually. I try to maintain a fairly inclusive list of upcoming games, which I call my "master game" list. If your game is in this list, it will show up when you search for it when
          drafting. If it doesn't, you can draft a "unlisted" game. I will frequently update the list of "master games", and the league manager can link a "unlisted" game to a "master game" at any
          point after the draft is completed, at no penalty to the player. However, if a game never receives a score from OpenCritic, you will never get any points from it. They are fairly inclusive,
          but pick an extremely obscure game at your own risk.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do the rosters work?</template>
      <template #body>
        <p>
          Each roster is made up of a number of “draft games”, “pickup games”, and “counter picks”. Draft games and pickup games are the games that you get points for. Any one game can only be on one
          roster within a single league. Counter picks work a bit different and are described below.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What's this "Hype Factor" thing I see when I click on a game?</template>
      <template #body>
        <p>
          "Hype Factor" is a measure of how highly anticipated a game is. It's a 0-100 value, with 100 being the best, derived from the percentage of leagues that draft a game, and what its average
          draft position is in those leagues. Only leagues that could have drafted a game, based on its settings and the date when the league draft are counted in the percentage.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How does the Auto Draft feature work?</template>
      <template #body>
        <p>
          If a player is not available at the scheduled draft time, they can set themselves on "Auto Draft". When this setting is on, the site will choose their games for them. Players can use the
          "Watch List" feature to rank the games they want to draft, and if their list is empty or if every game on it is taken, the site will choose the game with the highest hype factor that is
          still available. Counter picks are chosen in order of highest counter pick % across the entire site. Both of these stats are viewable on the Master Games List.
        </p>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="bidding-system" class="mt-4">Bidding System</h2>
    <collapseCard>
      <template #header>What is a “draft game” vs a “pickup game”?</template>
      <template #body
        ><p>Draft games are chosen during the draft - turn by turn at the start of the year. Pickup games are chosen over the course of year (after the draft) by bidding on them.</p></template
      >
    </collapseCard>
    <collapseCard>
      <template #header>How does the 'secret' bidding system work?</template>
      <template #body>
        <p>
          If you’re familiar with Free Agency Acquisition Budget (FAAB) rules in fantasy football, it works like that. Essentially, any player that is interested in a game will place a secret "bid"
          for the game, using some of their available budget. Every player starts the year with $100 of budget. Then, on Saturday evenings at 8PM Eastern, the system will process those bids. The top
          bidder for any given game will receive the game and spend the money that they bid. The other players keep their money but do not get the game.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How does the 'public' bidding system work?</template>
      <template #body>
        <p>
          The 'public' bidding system is very similar to the standard 'secret' system, with one critical difference. The week is divided into two sections - the 'secret' section, and the 'public'
          section. From Saturday night, after the previous week of bids process, until Thursday night at 8PM Eastern, all bids are made privately, just like they are in the standard system.
        </p>

        <p>
          Then, on Thursday at 8PM, the names of all of the games that have active bids are made public to the rest of your league. The names of the players and the amounts being bid are not revealed,
          only the names of the games. From this point until bids process at 8PM on Saturday, players can edit the dollar amounts on the bids they have already made, or bid on a game that someone else
          has bid on that they haven't. However, players are
          <strong>not</strong>
          allowed to bid for a game that no one is currently bidding on. Additionally, any bids placed
          <em>before</em>
          the bids are revealed
          <strong>cannot</strong>
          be cancelled once they are revealed. However, a bid that was placed
          <em>during</em>
          the public bidding window
          <strong>can</strong>
          be cancelled.
        </p>

        <p>
          The intention of this system is to help prevent one "highly tuned in" player from dominating a league by always being the first to know about new games. If half of your players frequently
          find themselves saying something like: "Hey I didn't even know that game got announced and you already picked it up for $1. I have no shot at winning!", then you should consider this
          setting. If your leagues are already very competitive, we recommend sticking with the 'secret' bidding system.
        </p>

        <p>Since this feature was first added, some players have found ways to "game the system" a bit. Examples include:</p>
        <ul>
          <li>Bidding $0 on a game that you expect to be bad, with the intention of baiting another player into bidding on and winning the game.</li>
          <li>
            Bidding on more games than you have spots remaining, to disguise your true intentions. For example, you have one slot left, and you bid on 20 games, with the game you actually want at
            priority 1 with the highest dollar value.
          </li>
        </ul>
        <p>
          Both of these examples should be considered "bad faith bidding", or, bidding on a game that you don't actually intend to win. I have not figured out a way to have the site stop players from
          doing these things, but league managers should be aware of them and discourage them. They violate the spirit of the system.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How are counter picks handled in the public bidding system?</template>
      <template #body>
        <p>Leagues using the public bidding system also choose how counter picks are handled within it. There are three options:</p>
        <ul>
          <li>
            <strong>Public Counter Picks:</strong>
            Counter Pick bids are made visible on Thursday just like standard bids. After that point, further counter pick bids can only be placed on those games.
          </li>
          <li>
            <strong>Secret Counter Picks:</strong>
            Counter Pick bids are exempt from the public bidding system and remain secret throughout the week.
          </li>
          <li>
            <strong>Semi-Public Counter Picks:</strong>
            A middle ground between the previous two options. On Thursday, if at least one counter pick bid was placed, then that will be announced, and players can continue placing counter pick bids
            until the bids process. If no counter pick bids are placed before the Thursday reveal, then no counter pick bids can be placed for the rest of the week until bids process on Saturday
            night.
          </li>
        </ul>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What games are eligible?</template>
      <template #body>
        <p>
          Same rules as during the draft. The system will warn you if you try to bid on a game that has already been released or already has reviews, but be aware that the game also must be eligible
          at the times the bid process, not just when you make the bid. For example, if you bid on a game on Tuesday, and reviews come out on Friday, then the bid will fail come Saturday.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Will I still lose my money even if no one else is bidding on a game?</template>
      <template #body><p>Yes.</p></template>
    </collapseCard>
    <collapseCard>
      <template #header>Can I bid zero dollars on a game?</template>
      <template #body><p>Yes, unless your league sets a minimum bid amount.</p></template>
    </collapseCard>
    <collapseCard>
      <template #header>Can I bid on a game that doesn't come up when I search for games?</template>
      <template #body>
        <p>
          Unfortunately no. To bid on a game, it must be in the master database. I try to stay on top of upcoming releases, but if a game that you want is missing, you can use the
          <router-link :to="{ name: 'masterGameRequest' }">master game request form</router-link>.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>When are bids processed?</template>
      <template #body>
        <p>Bids (and drops, described below) are processed on Saturday evenings at 8PM Eastern (New York City time). While bids are processing, you will not be able to:</p>
        <ul>
          <li>Make bids</li>
          <li>Cancel bids</li>
          <li>Request drops</li>
          <li>Cancel drops</li>
          <li>Add/Remove Publisher Games post draft (as a manager)</li>
          <li>Associate Publisher Games</li>
        </ul>
        <p>
          The processing doesn't take long (no longer than 20 minutes, and probably much less). I only need to block these actions because if they happen during bid processing, it would cause
          conflicts with my algorithms.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How are ties handled on bids?</template>
      <template #body>
        <p>The default tiebreaker order is:</p>
        <ol>
          <li>Highest bid wins.</li>
          <li>Lowest projected points wins.</li>
          <li>The bid placed earlier wins.</li>
          <li>The player who was later in the draft order wins.</li>
        </ol>
        <p>However, leagues can choose to flip the 2nd and 3rd options, so that after highest bids, the next tiebreaker is the bid placed earlier.</p>
        <p>
          If your league uses 'special game slots', then points are counted towards your projection even if the game is not eligible for the slot it is in. The reason for this is to prevent players
          from intentionally moving games into slots they aren't eligible for in order to decrease their projected points while trying to win a bid tiebreak.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Drops and bids are processed at the same time? How does that work?</template>
      <template #body>
        <p>
          Drops run first, then bids. The system WILL allow you to bid on a game even if you have no slots left, but it will fail if there are no available when the bids actually run. This allows you
          to place a drop and a bid, have the drop process first, then you will have a spot for the bid to succeed. You can also use the 'conditional drop' option on your bid, which will drop the
          specified game
          <em>only if</em>
          you win the bid in question.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do "Pickup Counter Picks" work?</template>
      <template #body>
        <p>Pickup counter picks are like normal counter picks, but instead of taking them in the draft, you take them at any point in the year using the bidding system. A few notes on these:</p>
        <ul>
          <li>If you do not fill a pickup counter pick slot by the end of the year, you will lose 15 points.</li>
          <li>Your league can also set a "counter pick deadline", after which, you can only choose to counter pick a game with a confirmed release date.</li>
          <li class="nested-list">
            <ul>
              <li>A 'confirmed release date' means a single date, like "December 12th, 2022". A release date of "2022" does not count.</li>
              <li>The intention for this is to prevent players from waiting until the very end of the year to counter pick a game that is almost certain to not release that year.</li>
            </ul>
          </li>
          <li>
            You cannot counter pick a game that is already set to "Will Not Release". You are free to counter pick a game that you
            <em>think</em>
            will get delayed, but counter picking a game that is already delayed isn't an interesting 'bet', so it's not allowed. If we did allow it, that would be the entire counter pick strategy.
            Wait for a game to get delayed, and then counter pick that.
          </li>
          <li>
            Sometimes, a game will have extremely credible reports of a delay, but the developer/publisher will not confirm the delay. In that case, we will mark the game as "Delay in Contention", and
            then the game will not be counter pickable.
          </li>
        </ul>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="dropping-games" class="mt-4">Dropping Games</h2>
    <collapseCard>
      <template #header>How does the "dropping games" system work?</template>
      <template #body>
        <p>
          Leagues can choose to make players able to "drop" a game that they either drafted or picked up through bidding, freeing the spot for them to pickup a new game. There's a number of ways to
          customize this feature. Three different options can be set to a number OR unlimited:
        </p>
        <ul>
          <li>
            <strong>Will Not Release Droppable Games:</strong>
            The number (or unlimited) of games that are confirmed to not release in the league year that can be dropped.
          </li>
          <li>
            <strong>Will Release Droppable Games:</strong>
            The number (or unlimited) of games that ARE planned to release in the league year that can be dropped.
          </li>
          <li>
            <strong>"Any Unreleased" Droppable Games:</strong>
            The number (or unlimited) of games that can be dropped, whether they are planned to release or not.
          </li>
        </ul>

        <p>Games that have already released or already have review scores are never droppable.</p>

        <p>
          I admit that this feature is a little confusing and I'm still working on the best way to explain it. If you have questions, contact me and I'll try to help. Or, if you understand what I'm
          trying to say and have a better way to explain it, contact me and maybe your explanation will end up in this section.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do I drop a game?</template>
      <template #body>
        <p>
          Games are dropped in similar way to the way games are bid on. Drops are requested, and then those drops are processed on Saturday night at 8PM Eastern Time. The reason for this is to make
          sure that someone can't drop a game that releases and gets a bad score before my database recognizes that the game has been reviewed. Doing it this way allows us to confirm that all games
          being dropped have up to date information.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What happens if I drop a game that someone counter picked?</template>
      <template #body>
        <p>
          Your game is dropped, but the counter pick the other player has stays and is not affected. However, if your league has the "counter picks block drops" option on, then you will not be able to
          drop a game if it has been counter picked by another player.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do I drop a game that is not linked to a master game?</template>
      <template #body>
        <p>
          The dropping system won't let you. This is because it's impossible for me to decide how to handle a game that is not linked to a master game. Each league has to decide how to handle these
          cases themselves. League managers can use "Remove Publisher Game" to remove the game and "Edit Publishers" to manually adjust the amount of games the publisher has dropped.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do "Super Drops" work?</template>
      <template #body>
        <p>
          A super drop allows a player to drop any one of their games, immediately, no questions asked. Even if the game is already released, even if it's been counter picked, even if it is a counter
          pick. You also don't need to wait for the drop to process on Saturday, it happens immediately instead.
        </p>
        <p>
          This mechanic is intended to help players that have fallen far behind in their league. League managers can decide to grant a player a super drop manually using the "Edit Publishers" option.
          Additionally, leagues can also turn on "Automatic Super Drops". If this option is enabled, starting September 1st of a given year, any player that has less than 65% of the projected points
          of the player with the most projected points will be given a super drop automatically. Only one super drop can be granted per player in this way, but it doesn't matter what the current date
          is when the condition is met, just that it is September 1st or greater. That means that if a player doesn't meet the criteria on September 1st, but then falls further behind, they will get
          the super drop once they become eligible for it.
        </p>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="trades" class="mt-4">Trades</h2>
    <collapseCard>
      <template #header>How do trades work?</template>
      <template #body>
        <p>Your league can choose whether or not to allow trades. If allowed, trades become available after the draft is over. The following rules apply:</p>
        <ul>
          <li>Trades are always between 2 players.</li>
          <li>Each side can include any number of games as well as any budget ($) they have available.</li>
          <li>Each side must include something in the trade.</li>
          <li>Trades do not have to be "even", you can trade 2 games for one, or 5 games for 1 if you really want.</li>
          <li>Any game is tradeable, including counter picks and games that have already released.</li>
          <li>You can't trade anything outside of the current year (no trading for next year's draft picks, for example).</li>
        </ul>
        <p>This is how the process of a trade works:</p>
        <ul>
          <li>One player in your league proposes a trade with another player.</li>
          <li>That player can choose to accept or decline.</li>
          <li>If the trade is accepted, other players in the league get a chance to "vote" on whether or not they want the trade to be accepted.</li>
          <li>If the league agrees that the trade is a fair trade, then the league manager can "execute" the trade, and the games and money will change hands.</li>
        </ul>
        <p>
          Note that the "votes" by the league members are not "votes" in the democracy sense. League managers should weigh them when deciding what to do with the trade, but ultimately, they have full
          control.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What are the trade system options?</template>
      <template #body>
        <p>League managers choose a trade system when creating or editing a league year.</p>
        <ul>
          <li>
            <strong>No Trades:</strong>
            Trades are disabled for the league.
          </li>
          <li>
            <strong>Standard:</strong>
            Trade proposals are visible to the league as soon as they are proposed. Other league members can see active proposals, and public trade notifications can be sent to Discord if the league
            has Discord integration enabled.
          </li>
          <li>
            <strong>Private Until Accepted:</strong>
            New proposals are visible only to the two players involved. If the counterparty accepts the trade, it becomes visible to the rest of the league for the normal review and voting process.
            Proposals that are rescinded, rejected, or expire before being accepted stay private and do not appear in trade history.
          </li>
        </ul>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What is a "fair trade"?</template>
      <template #body>
        <p>
          When a trade in your league is under consideration, you should ask "is this trade reasonable?" A reasonable trade is beneficial to both parties. The following situations are cases where
          trades should not be approved:
        </p>
        <ul>
          <li>A player is already losing and has agreed to a bad trade to help the other player beat a third player not involved in the trade.</li>
          <li>A player is taking a bad trade this year with the understanding that they will be 'paid back' next year.</li>
          <li>You suspect that there is some other "shady deal" going on, such as real money being exchanged behind the scenes.</li>
        </ul>
        <p>
          However, you should
          <em>not</em>
          be considering whether or not this trade is good for
          <em>you.</em>
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Can you trade for a game that you have already counter picked?</template>
      <template #body>
        <p>
          The system will let you do it. This would mean you would have a game as both a standard game and a counter pick, which is guaranteed to get you exactly 0 points no matter what. Your league
          might want to decide that this isn't allowed in your league though.
        </p>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="scoring">Scoring</h2>
    <collapseCard>
      <template #header>How does scoring work?</template>
      <template #body>
        <p>
          A game's score is based on its score from
          <a href="https://opencritic.com/" target="_blank">
            opencritic.com
            <font-awesome-icon icon="external-link-alt" size="sm" class="me-0" /> </a
          >. Your team will gain or lose points based upon how well your game reviews. Only critic reviews are taken into account. For every point above a 70 on OpenCritic, your game gets you one
          point. For every point below 70, you lose one point. If a game doesn’t release in the year you are playing, it is treated as getting a 70, and therefore 0 points.
        </p>

        <p>
          Leagues can also choose to give "bonus points" for games that score over 90. This used to be the default, but is now an option. If you enable this, and a game scores above a 90, every point
          above 90 is worth two points. So if a game gets a 94, you get 20 points for 70 through 90, and 8 points for 90 through 94, for a total of 28 points for the 94. To be truthful, any option
          other than 1 is a bit of a "legacy feature", and I'd recommend you stick with 1.
        </p>

        <p>
          Another special rule is that there are diminishing returns on how much a very bad game hurts you. Each point from 60 through 70 loses you one point, but every 10 point range below that, each
          point is worth half of the range above it. I realize that sounds complicated, but I will provide examples below. The effect is that you can never lose more than 20 points, no matter how bad
          a game is.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What is a “counter pick”?</template>
      <template #body>
        <p>
          After everyone has drafted their roster of games, the players will draft their counter picks. A counter pick is a game from someone else’s roster, but instead of getting points for it, you
          <em>lose</em> points for it. The goal is to choose a game from someone else’s team that you think will be bad, or one that you think won't even release.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>If I counter pick a game that scores below a 70, will I gain points?</template>
      <template #body><p>Yes.</p></template>
    </collapseCard>
    <collapseCard>
      <template #header>If I counter pick a game that doesn't come out, what do I get?</template>
      <template #body
        ><p>Both players get 0 points in this case. This should be considered a good result for the counter picker and a bad result for the person who actually chose the game.</p></template
      >
    </collapseCard>
    <collapseCard>
      <template #header>Can I see some scoring examples?</template>
      <template #body>
        <div class="table-responsive">
          <table class="table table-striped table-bordered">
            <thead>
              <tr class="bg-primary">
                <th>Game Name</th>
                <th>OpenCritic Score</th>
                <th>Fantasy Points</th>
                <th>Counter Pick Points</th>
                <th>Notes</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>Resident Evil Requiem</td>
                <td>89</td>
                <td>19</td>
                <td>-19</td>
                <td></td>
              </tr>
              <tr>
                <td>Marvel's Wolverine</td>
                <td>75</td>
                <td>5</td>
                <td>-5</td>
                <td></td>
              </tr>
              <tr>
                <td>Grand Theft Auto VI</td>
                <td>98</td>
                <td>28</td>
                <td>-28</td>
                <td>
                  <p>This would score 36 points if your league uses "2 points per point over 90". That would look like this:</p>
                  <ul class="list-unstyled mb-0">
                    <li>1 point per point for 70->90</li>
                    <li>2 points per point for 90->98</li>
                  </ul>
                </td>
              </tr>
              <tr>
                <td>Fallout 76</td>
                <td>52</td>
                <td>-14</td>
                <td>14</td>
                <td>
                  <ul class="list-unstyled mb-0">
                    <li>-1 point per point for 60->70</li>
                    <li>-0.5 points per point for 52->60</li>
                  </ul>
                </td>
              </tr>
              <tr>
                <td>Left Alive</td>
                <td>38</td>
                <td>-17.75</td>
                <td>17.75</td>
                <td>
                  <ul class="list-unstyled mb-0">
                    <li>-1 point per point for 60->70</li>
                    <li>-0.5 points per point for 50->60</li>
                    <li>-0.25 per point for 40->50</li>
                    <li>-0.125 per point for 38->40</li>
                  </ul>
                </td>
              </tr>
              <tr>
                <td>Fable</td>
                <td>Delayed to 2027</td>
                <td>0</td>
                <td>0</td>
                <td>This assumes a 2026 league.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What order are counter picks chosen in?</template>
      <template #body>
        <p>
          Counter picks are normally drafted in a snake draft - just like the regular games. However, the player who went <em>last</em> in the regular draft always goes first when it comes time to
          draft counter picks.
        </p>
        <p>
          However, if your league drafts an even number of counter picks, we recommend that you use the new "Linear" option, which prevents the player with the last pick of standard games from also
          having the final counter pick, which is often the most punishing.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What's a manual score?</template>
      <template #body>
        <p>
          If for some reason you don't agree with my methodologies, you can choose to manually assign a score. For example, if a game is released but never appears on OpenCritic, you could choose to
          add manual score from another site - hopefully one you decided on ahead of time. Or, if you think you should be able to draft specific episodes of an episodic series, you'll have to manually
          score those as well. See the
          <a href="#eligibility">eligibility</a>
          section for more on episodic games.
        </p>
        <p>This same feature can be used in conjunction with "Custom Scoring" slots to create special "house rules".</p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>My game has a critic score but no points. What gives?</template>
      <template #body>
        <p>
          In most leagues, the game needs to release before you get the points. So if reviews come out 3 days before the game, you will see a critic score but no points for a few days. The only time
          this will actually make a difference is if a game comes out in early January but has reviews come out in late December. In that case, you won't get the points for the year, because the game
          didn't come out.
        </p>
        <p>The two exceptions to this rule are:</p>
        <ul>
          <li>Leagues that use "Only Needs Score" mode, which means you can get points as soon as a game has an OpenCritic score.</li>
          <li>Slots that use "Custom Scoring", which lets a league define their own rules separate from critic scores.</li>
        </ul>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>I see a score on OpenCritic but not in my league. Why?</template>
      <template #body>
        <p>
          My database probably hasn't refreshed yet. That happens every two hours. I don't want to hit OpenCritic's API more frequently than I have to, as doing so involves a bunch of rapid requests.
          Additionally, I have to manually enter the "OpenCritic ID" for every game in the master games list. OpenCritic doesn't usually add a game until it is close to release, so I need to check
          frequently to see if they have added new games. If you notice a particular game that is missing a score, feel free to let me know. If a score is just out of sync, it'll be fixed soon.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>A game is linked to an OpenCritic page but there is no score. Why?</template>
      <template #body><p>OpenCritic only generates and displays an average score once there are at least three "Top Critic" reviews. This is the score that Fantasy Critic uses.</p></template>
    </collapseCard>
    <collapseCard>
      <template #header>One of my games was released but never got enough reviews to have a score on OpenCritic. Can I drop it?</template>
      <template #body>
        <p>
          By default, no. There are some games that come with an inherent risk of not getting enough reviews. For example, obscure indie games, games that have been in early access for a long time,
          free to play games, and free DLC for already released games. Judging this risk is part of selecting your games. Your league is free to make a "house rule" and allow games in this situation
          to be dropped, if you so choose.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>When are critic scores locked in?</template>
      <template #body>
        <p>At the very end of the year. Usually scores don't change after the first few weeks a game has been out, but there's no reason to "lock" scores until it's time to determine the winner.</p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do projected points work?</template>
      <template #body>
        <p>
          The projected points system uses an algorithm to predict what score an individual game will get using a linear regression algorithm based on popularity of games on the site versus the score
          the game ultimately gets. Additionally, any empty slots will be given an estimated point value as well, as it is assumed that you will eventually fill those slots.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What's the "Pre-Release projected points"?</template>
      <template #body><p>This is the last "projected points" values before a game was reviewed. The idea is to compare what a game was projected to get vs. what it actually got.</p></template>
    </collapseCard>
  </section>

  <section>
    <h2 id="eligibility" class="mt-4">Eligibility</h2>
    <collapseCard>
      <template #header>How does the "tags" system work?</template>
      <template #body>
        <p>
          All games have one or more "tags", such as "Remake", "New Game", or "Yearly Installment". The league manager can choose what tags are and are not allowed. Mouse over any tag to see a
          description of it.
        </p>

        <div v-if="allTags">
          <span v-for="tag in allTags" :key="tag.name">
            <masterGameTagBadge :tag-name="tag.name"></masterGameTagBadge>
          </span>
        </div>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do you decide what kind of a "remake" a game is?</template>
      <template #body>
        <div v-if="allTags">
          <p>There are several "remake" tags, and they go in this order, from "most remade" to "least remade":</p>

          <masterGameTagBadge tag-name="Reimagining"></masterGameTagBadge>
          &gt;
          <masterGameTagBadge tag-name="Remake"></masterGameTagBadge>
          &gt;
          <masterGameTagBadge tag-name="PartialRemake"></masterGameTagBadge>
          &gt;
          <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>

          <p>
            There is also
            <masterGameTagBadge tag-name="DirectorsCut"></masterGameTagBadge>
            , which is somewhere around
            <masterGameTagBadge tag-name="PartialRemake"></masterGameTagBadge>
            and
            <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
            , but it's hard to say for sure what order it goes in.
          </p>
          <p>
            As for how we decide what a game is, we judge where a game falls based on the information available before release. If the game has a close comparison, that will be used as a precedent.
            For example, when deciding how to classify 'Pokémon Brilliant Diamond and Shining Pearl', we considered what the prior Pokemon remakes would be classified as. When things aren't entirely
            clear, we will generally lean on "more remade" rather than "less remade".
          </p>
          <p>
            We have a
            <a href="https://tiermaker.com/list/video-games/fantasy-critic-remake-levels-585753/1752747" target="_blank">
              tier list
              <font-awesome-icon icon="external-link-alt" />
            </a>
            lays out a lot of examples, and we use it to guide our decisions.
          </p>
          <p>If you want to get involved in these making these decisions, we talk about this frequently on our Discord.</p>
          <a href="https://discord.gg/dNa7DD3" target="_blank">
            <font-awesome-icon :icon="['fab', 'discord']" size="lg" class="discord-icon" />
            Join our Server
          </a>
        </div>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>I don't agree with your tags! My league allows "remakes" but "Tony Hawk 1 + 2" is really just a remaster. It shouldn't be allowed!</template>
      <template #body>
        <p>
          It's up to your league and ultimately up to your league manager. League managers can override the eligibility rules and assign the game you want to your team during the draft. Additionally,
          outside of the draft, the league manager can manually 'allow' or 'ban' a specific game, which either allows or blocks players from bidding on the game. Whether you are making these
          exemptions at the draft or during the year, your league should agree on whether or not they want to allow the exception.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do episodic games work?</template>
      <template #body>
        <p>
          If no game from an episodic series has come out, you can select the game as a whole. If episodes have already come out, then the game will not be eligible. If you do have an episodic game on
          your roster, and only some of the episodes come out, then we use the average critic score of the released episodes. If the entire game has been released, the game usually receives reviews
          for the game as whole, and we use that score.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do early access games work?</template>
      <template #body>
        <p>
          There are two tags related to early access games. You can use them to choose to ban games from being drafted/picked up if they are already playable in early access, or, alternatively, if
          they are even PLANNED for early access. It's important to note that games will not receive points until they are "fully released", meaning games do not get points while still in early
          access. This is true even if they get reviews while in early access, which is rare.
        </p>
        <p>
          One other option that leagues can choose to enable is "Only Needs Score" mode, which would mean that an early access game that gets reviews and an OpenCritic score
          <em>would</em>
          count for points.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Why can't I ban 'Planned for Early Access' without also banning 'Currently in Early Access'?</template>
      <template #body>
        <p>This used to be allowed, but truthfully never should have been. Consider this scenario:</p>
        <ul>
          <li>A game is announced on February 5th, 2022. It will go into early access on March 3rd, 2022, and have a full release on October 10th, 2022.</li>
          <li>Let's say you want to allow both 'Planned for Early Access' and 'Currently in Early Access'.</li>
          <li class="nested-list">
            <ul>
              <li>
                On February 5th, 2022, the game becomes draftable/biddable. It remains draftable/biddable up until either its full release on October 10th, 2022, or when it gets reviews, whichever
                comes first.
              </li>
              <li>Most of the time, a game will not get critic reviews while in early access. However, it does happen sometimes, and that does mean you can't draft or bid on the game.</li>
            </ul>
          </li>
          <li>Now consider what happens if you BAN both 'Planned for Early Access' and 'Currently in Early Access'.</li>
          <li class="nested-list">
            <ul>
              <li>On February 5th, 2022, the game is immediately 'Planned for Early Access', so you cannot ever bid on it or draft it.</li>
            </ul>
          </li>
          <li>Now consider what happens if you allow 'Planned for Early Access', but not 'Currently in Early Access'.</li>
          <li class="nested-list">
            <ul>
              <li>On February 5th, 2022, the game becomes draftable/biddable. It remains draftable/biddable up until either it enters early access on March 3rd, 2022.</li>
            </ul>
          </li>
          <li>Finally, consider what happens if you allow 'Currently in Early Access', but not 'Planned for Early Access'.</li>
          <li class="nested-list">
            <ul>
              <li>
                On February 5th, 2022, the game is immediately 'Planned for Early Access', so you cannot bid on it or draft it. However, when the game enters early access on March 3rd, 2022, now it is
                'Currently in Early access', which IS allowed, so now you CAN bid on it/draft it up until its full release on October 10th, 2022, or when it gets reviews, whichever comes first.
              </li>
              <li>We believe that this setup should not be allowed, due to its confusing nature. It's also a nightmare to code for.</li>
            </ul>
          </li>
        </ul>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>Why can't I ban 'Will Release Internationally First' without also banning 'Released Internationally'?</template>
      <template #body><p>See the above answer about 'Planned for Early Access' and 'Currently in Early Access', because the same logic applies.</p></template>
    </collapseCard>
    <collapseCard>
      <template #header>How are "re-releases" of games that were never released in North America handled?</template>
      <template #body>
        <p>
          This one is complicated. For example, if a game came out in Japan, but not North America, and then some time later, the game is updated with a new release in Japan and
          <em>that</em>
          release comes out in North America, the tags on the "updated release" will reflect the fact that "this version" of the game has not released anywhere yet, and therefore will not have a
          "Released Internationally" tag.
        </p>

        <p>Here are some examples for clarity:</p>

        <div class="table-responsive">
          <table class="table table-striped table-bordered">
            <thead>
              <tr class="bg-primary">
                <th>Game Name</th>
                <th>Tags</th>
                <th>Notes</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>Rune Factory 5</td>
                <td>
                  <masterGameTagBadge tag-name="NewGame"></masterGameTagBadge>
                  <masterGameTagBadge tag-name="ReleasedInternationally"></masterGameTagBadge>
                </td>
                <td>
                  This example is here as a baseline, as this is simply a game that was released in Japan before it was released in North America. The version of the game released in North America is
                  basically the same as the one released in Japan, save for the localization. It was also released on the same platform in both regions.
                </td>
              </tr>
              <tr>
                <td>The Legend of Heroes: Trails from Zero</td>
                <td>
                  <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
                  <masterGameTagBadge tag-name="ReleasedInternationally"></masterGameTagBadge>
                </td>
                <td>
                  This game has been released a number of times:
                  <ul>
                    <li>On PSP in Japan in 2010</li>
                    <li>On PC in China in 2011</li>
                    <li>On PS Vita in Japan in 2012</li>
                    <li>On PC in Japan in 2013</li>
                    <li>On PS4 in Japan in 2020</li>
                    <li>On Switch in Japan in 2021</li>
                  </ul>

                  It will release world wide, including in North America, in Fall of 2022 on PC, PS4, and Switch. This world wide release can be considered a remaster of the original PSP game.
                  However, this version is already released elsewhere, it is consider both a remaster and "released internationally".
                </td>
              </tr>
              <tr>
                <td>Earthbound Beginnings</td>
                <td>
                  <masterGameTagBadge tag-name="Port"></masterGameTagBadge>
                </td>
                <td>This is a port of Mother 1 for the Famicom to the Wii U.</td>
              </tr>
              <tr>
                <td>River City Girls Zero</td>
                <td>
                  <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
                </td>
                <td>This game was originally released on the Super Famicom in 1994, now remastered for modern platforms.</td>
              </tr>
              <tr>
                <td>The Great Ace Attorney Chronicles</td>
                <td>
                  <masterGameTagBadge tag-name="Remaster"></masterGameTagBadge>
                </td>
                <td>This game is a compilation of two Nintendo 3DS games that never came out in North America, remastered for Nintendo Switch.</td>
              </tr>
              <tr>
                <td>Bravely Default</td>
                <td>
                  <masterGameTagBadge tag-name="DirectorsCut"></masterGameTagBadge>
                  <masterGameTagBadge tag-name="ReleasedInternationally"></masterGameTagBadge>
                </td>
                <td>
                  Bravely Default was originally a Japan-only 3DS game called "Bravely Default: Flying Fairy", released in 2012. In 2013, an expanded version was released, again only in Japan, called
                  "Bravely Default: For The Sequel". Then, in 2014, "Bravely Default: For The Sequel" was released in North America as "Bravely Default". This version is best described as a
                  "Director's Cut" of the original.
                </td>
              </tr>
              <tr>
                <td>Famicom Detective Club</td>
                <td>
                  <masterGameTagBadge tag-name="Remake"></masterGameTagBadge>
                </td>
                <td>This was originally released as two separate Famicom games, never released in North America. It's a fairly substantial remake over the original.</td>
              </tr>
              <tr>
                <td>Live A Live</td>
                <td>
                  <masterGameTagBadge tag-name="Remake"></masterGameTagBadge>
                </td>
                <td>This was originally a Super Famicom game, never released in North America.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What's the definition of a 'New Gaming Franchise'?</template>
      <template #body>
        <p>I admit this is tricky, so here's a list of criteria that we consider:</p>

        <p>
          Signs a game
          <em>is</em>
          a 'New Gaming Franchise':
        </p>
        <ul>
          <li>Is this game an obvious, clear as day new IP?</li>
          <li class="nested-list">
            <ul>
              <li>Demon's Souls (2009), Celeste, Death's Door</li>
            </ul>
          </li>
          <li>Is this game a 'spiritual successor' but not the same fictional universe?</li>
          <li class="nested-list">
            <ul>
              <li>Elden Ring, Back 4 Blood, Yooka-Laylee</li>
            </ul>
          </li>
          <li>Is this game based on a property that has never been a video game before?</li>
          <li class="nested-list">
            <ul>
              <li>Cyberpunk 2077, Metro 2033</li>
            </ul>
          </li>
          <li>
            Is this game based on a public domain IP, and
            <em>this adaptation</em>
            is new?
          </li>
          <li class="nested-list">
            <ul>
              <li>Sherlock Holmes: The Mystery of the Mummy (2002), The Sinking City</li>
            </ul>
          </li>
          <li>Is this game 'very on brand' for a developer but nonetheless not a sequel?</li>
          <li class="nested-list">
            <ul>
              <li>Triangle Strategy</li>
              <li>Rock Band</li>
            </ul>
          </li>
          <li>Is this a real world simulation with licensed elements, and the developer/publisher has not created a simulation of this type before?</li>
          <li class="nested-list">
            <ul>
              <li>Skate (2005)</li>
              <li>F1 Management 2022</li>
              <li>NFL 2K (1999)</li>
            </ul>
          </li>
          <li>Does this game have "easter eggs" or guest characters that are from an existing game, but these are not the focus of the game, and this is otherwise clearly a New Gaming Franchise?</li>
          <li class="nested-list">
            <ul>
              <li>Brawlhalla</li>
              <li>Yooka-Laylee (Shovel Knight makes an appearance)</li>
              <li>The Last of Us (Teased in Uncharted 3)</li>
            </ul>
          </li>
        </ul>

        <p>
          Signs a game
          <em>is not</em>
          a 'New Gaming Franchise'
        </p>
        <ul>
          <li>Is this game better defined as a sequel, spinoff, or reboot?</li>
          <li class="nested-list">
            <ul>
              <li>Tomb Raider (2013), Prince of Persia (2008), Gears Tactics, Project L (League of Legends fighting game)</li>
            </ul>
          </li>
          <li>
            Is this game based on a fictional IP, that is
            <em>not</em>
            in the public domain, that IS represented in video games?
          </li>
          <li class="nested-list">
            <ul>
              <li>Spider Man (2018), Gotham Knights, Wonder Woman</li>
            </ul>
          </li>
          <li>Is this a real world simulation with licensed elements, and a direct follow up to another game?</li>
          <li class="nested-list">
            <ul>
              <li>The WWE games switched publishers in 2014 and switched developers in 2020, but in neither case are they a New Gaming Franchise.</li>
              <li>Blitz: The League (2005) is a follow up to NFL Blitz Pro (2003), but without the NFL license.</li>
            </ul>
          </li>
        </ul>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What is a 'Special Game Slot'?</template>
      <template #body>
        <p>
          Special game slots have been around for a while, but have been significantly expanded for 2027. You can use these options to deeply customize the rules for your league, on a game by game
          basis. Some examples:
        </p>

        <ul>
          <li>
            Require that games in a slot must have certain tags. For example, you can choose to ban 'Expansion Packs' in general, but then specify that one slot
            <em>must</em>
            be an expansion pack. Then, every player must have exactly one 'Expansion Pack'.
          </li>
          <li>
            Require that a slot cannot have certain tags. This is particularly useful for counter picks. You can, for example, ban counter picking unannounced games or yearly installments, if your
            league allows those.
          </li>
          <li>In a Multi-Draft League, lock a slot until a specific draft.</li>
          <li>
            Enforce that a slot must be filled before or after a certain date. This can be useful to make sure people have to stay engaged throughout the year, rather than filling their whole roster
            at the start or end of the year.
          </li>
          <li>
            Enforce that a game must be released within a certain date range. You could use this to enforce that every player must have a certain number of games releasing per quarter, for example.
          </li>
          <li>Define your own entirely custom scoring rules, to be managed on a per-game basis.</li>
        </ul>

        <p>
          In each case, a slot will only give points for games that meet its designated requirements. If you use the "Custom Scoring" option, those requirements are entirely up to your league, and
          points are granted manually by the league manager.
        </p>

        <p>
          A good way to think of this is like "positions" in Fantasy Football. You don't just draft 11 "players", you have quarterbacks, running backs, wide receivers, etc, each of which have
          designated slots. In Fantasy Critic, these "positions" are the tags, so you can have "Remake" slot, a "Currently in Early Access" slot, and a "Virtual Reality" slot, if you so desire.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>How do I move games into a special slot?</template>
      <template #body>
        <p>
          The system should assign a game to the best slot when drafted or picked up. However, if you do need to move a game in your roster, this can be done at the My Publisher Details page, found
          under the Player Actions tab.
        </p>
      </template>
    </collapseCard>
    <collapseCard>
      <template #header>What happens if a game is in a slot it is not eligible for?</template>
      <template #body>
        <p>This can happen in any league, whether or not the league uses special slots, for a few different reasons:</p>
        <ul>
          <li>A game's tags changed after a correction was made.</li>
          <li>The player picked up a game and there were no eligible slots it could fit in.</li>
          <li>The player intentionally moved a game into a slot it's not eligible for. This used to be possible but no longer is.</li>
        </ul>

        <p>
          A game in a slot it isn't eligible receives no points, unless the game received negative points, then the points still count. A game's projected points also always count towards tiebreakers
          on bids, to prevent players from trying to game the tiebreaker system.
        </p>

        <p>
          Generally speaking, players should always be putting their games into slots they are eligible for. Intentionally keeping games in ineligible slots in order to free up 'more valuable' slots
          is outside of the spirit of Fantasy Critic.
        </p>

        <p>Some reasonable options are:</p>
        <ul>
          <li>The player can reorganize their games so everything is eligible.</li>
          <li>The league manager can override a game's tags if the league disagrees with the tags the site decided.</li>
          <li>The player can drop the game (depending on the league settings).</li>
          <li>The league could decide to give the player a "free drop" regardless of the league settings if they decide that this game should not be eligible.</li>
          <li>The player could trade the game to another player.</li>
        </ul>
      </template>
    </collapseCard>
  </section>

  <section>
    <h2 id="winning" class="mt-4">Winning</h2>
    <collapseCard>
      <template #header>What do I get if I win?</template>
      <template #body>
        <p>
          That’s totally up to your league. This site doesn’t provide any prizes. Look to fantasy sports for advice on how to structure any winnings you want to play for. My personal favorite is to
          end the year with a group dinner where the winner doesn't pay, and then do the draft for the next year right after that.
        </p>
      </template>
    </collapseCard>
  </section>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useInterLeagueStore } from '@/store/interLeagueStore';
import CollapseCard from '@/components/generic/collapseCard.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

definePage({
  name: 'faq',
  meta: {
    title: 'Frequently Asked Questions',
    isPublic: true
  }
});

export default defineComponent({
  components: {
    CollapseCard,
    MasterGameTagBadge
  },
  computed: {
    ...mapState(useInterLeagueStore, ['allTags'])
  }
});
</script>
