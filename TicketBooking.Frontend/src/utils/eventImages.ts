import type { EventItem, EventType } from '../types/api';

// The API has no images. Photos are chosen from the event name, or from a stable pool per category.
const byKeyword: [RegExp, string][] = [
  [/summer|ver[eë]s/i, 'concert-crowd'],
  [/electronic|dj|techno/i, 'concert-neon'],
  [/acoustic|akustik|guitar|kitar/i, 'concert-acoustic'],
  [/international|nd[eë]rkomb/i, 'concert-stage'],
  [/basket/i, 'match-basketball'],
  [/football|futboll/i, 'match-stadium'],
  [/artificial|intelligence|\bai\b/i, 'conference-talk'],
  [/business|innovation|biznes/i, 'conference-hall'],
  [/technolog|teknolog/i, 'conference-audience'],
];

const pools: Record<EventType, string[]> = {
  Concert: ['concert-crowd', 'concert-neon', 'concert-stage', 'concert-red', 'concert-acoustic'],
  Conference: ['conference-audience', 'conference-talk', 'conference-hall'],
  Match: ['match-stadium', 'match-night'],
};

export const categoryImage: Record<EventType, string> = {
  Concert: '/images/concert-red.webp',
  Conference: '/images/conference-hall.webp',
  Match: '/images/match-night.webp',
};

export function eventImage(event: Pick<EventItem, 'id' | 'name' | 'type'>): string {
  const match = byKeyword.find(([pattern, file]) => pattern.test(event.name) && file.startsWith(event.type.toLowerCase()));
  const pool = pools[event.type];
  const hash = [...event.id].reduce((sum, char) => sum + char.charCodeAt(0), 0);
  return `/images/${match?.[1] ?? pool[hash % pool.length]}.webp`;
}
