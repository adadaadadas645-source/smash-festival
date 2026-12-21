// Duck Race bots that keep up with the players (for the backend, src/.../rules.ts). NOT part of the Unity build.
//
// The game app does not make the Duck Race's rivals: the server does (rules.ts, botAt and raceRows). Every place in a
// group of 50 that no real player has taken is a bot, and today a bot's ducks only follow the clock (2 to 60 ducks by
// the end of the race), whatever the players do. With the x10, x50 and x100 multipliers a player soon has hundreds of
// ducks, so the bots fall far behind and the list opens wide gaps.
//
// What changes: the first bots of a group follow the group's best real player.
// - The more the leader has, the more they have: each sits at its own share of the leader's ducks, 78% to 97%.
// - Right after the leader wins a level they fall back a little (the leader pulls ahead); the longer the leader waits,
//   the closer they creep (over about three hours), so they come very near to first place, and sometimes drop again.
// - A leader who plays very well (about STRONG_PACE ducks over the whole race, or more at that point of it) is never
//   passed: the bots stay just under. Below that pace the first bot may pass the leader by up to 2%, so first place has
//   to be earned.
// - The other bots keep their old ducks-by-the-clock, so the rest of the list looks as before.
// Every viewer still sees the same bot at the same ducks, as now: it depends only on the race, the group, the place,
// the time and the group's leader.
//
// To apply: in the backend's rules.ts replace botAt and raceRows with the two below (keep the imports, NAMES, AVATARS,
// hash, orderKey, RACERS and Period that are already there). service.ts calls raceRows(race, number, players, now)
// exactly as before; nothing else changes. Tune STRONG_PACE and CHASERS after a race or two.

/** Bots that follow the leader. */
const CHASERS = 6;
/** Their shares of the leader's ducks, from the first bot down. */
const CHASE_SHARE = [0.97, 0.94, 0.9, 0.86, 0.82, 0.78];
/** A leader with this many ducks over a whole race (pro rata before its end) plays very well and is never passed. */
const STRONG_PACE = 400;
/** How long the bots take to creep back up after the leader's last win. */
const CREEP_MS = 3 * HOUR;

/** Who runs in a place nobody has taken: the same one, at the same points, for everyone who looks.
 *  `lead`: the group's best real player, if any; `chase`: this bot's order among the bots (0 = first). */
export function botAt(race: Period, group: number, place: number, now: number, lead?: { points: number; reachedAt: number }, chase = -1): Racer {
  const h = (k: string) => hash(`${race.id}|${group}|${place}|${k}`);
  const part = (k: string) => (h(k) % 10_000) / 10_000;
  // Most win a few levels, a few win many.
  const last = 2 + Math.floor(58 * part('last') ** 2.4);
  const gone = Math.min(1, Math.max(0, (now - race.startsAt) / (race.endsAt - race.startsAt)));
  // It begins some time after the start and goes at its own pace.
  const from = part('from') * 0.35;
  let points = Math.floor(last * Math.min(1, Math.max(0, (gone - from) / (0.97 - from))));
  let reachedAt = race.startsAt + Math.floor((race.endsAt - race.startsAt) * part('reached'));

  if (lead && lead.points > 0 && chase >= 0 && chase < CHASERS) {
    const at = Math.min(now, race.endsAt);
    // 0 just after the leader's last win, 1 after CREEP_MS without one; each bot at its own speed.
    const creep = Math.min(1, Math.max(0, (at - lead.reachedAt) / (CREEP_MS * (0.7 + 0.6 * part('creep')))));
    const base = CHASE_SHARE[chase] - 0.02 + 0.04 * part('share');
    // Just after a win: 8% further back. Given time: up to 6% nearer than its share.
    let share = base - 0.08 + 0.14 * creep;
    const strong = lead.points >= STRONG_PACE * Math.max(0.05, gone);
    const roof = strong ? 0.985 : chase === 0 ? 1.02 : 0.995;
    share = Math.min(roof, share);
    const follow = Math.floor(lead.points * share);
    if (follow > points) {
      points = follow;
      // Reached its ducks a little after the leader reached theirs, so a tie goes to the leader.
      reachedAt = Math.min(race.endsAt, Math.max(lead.reachedAt + 60_000, reachedAt));
    }
  }

  const n = h('number') % 3 === 0 ? '' : String(1 + (h('digits') % 98));
  return {
    id: `bot_${h('id').toString(36)}`,
    name: NAMES[h('name') % NAMES.length] + n,
    avatar: AVATARS[h('avatar') % AVATARS.length],
    points,
    reachedAt,
    bot: true,
  };
}

/** A group as it stands: its players, the empty places filled, in order. */
export function raceRows(race: Period, group: number, players: Racer[], now: number): Array<Racer & { rank: number }> {
  const rows = players.slice(0, RACERS);
  let lead: { points: number; reachedAt: number } | undefined;
  for (const p of rows) if (!p.bot && p.points > 0 && (!lead || p.points > lead.points)) lead = { points: p.points, reachedAt: p.reachedAt };
  const first = rows.length;
  for (let place = first; place < RACERS; place++) rows.push(botAt(race, group, place, now, lead, place - first));
  rows.sort((a, b) => orderKey(b.points, b.reachedAt) - orderKey(a.points, a.reachedAt));
  return rows.map((r, i) => ({ ...r, rank: i + 1 }));
}
