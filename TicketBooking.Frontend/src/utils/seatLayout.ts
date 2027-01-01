import type { EventType, Seat } from '../types/api';

// The API has no coordinates or rows, so this builds an illustrative layout that is always
// the same for the same seats. It does not describe the real venue.

export interface PlacedSeat {
  seat: Seat;
  row: string;
  x: number;
  y: number;
}

export interface SeatLayout {
  width: number;
  height: number;
  seats: PlacedSeat[];
  rowLabels: { text: string; x: number; y: number }[];
  venue: { x: number; y: number; width: number; height: number };
}

export const SEAT_SIZE = 30;
const PITCH = 36;
const MARGIN = 44;

const byNumber = (a: Seat, b: Seat) => a.number - b.number;

export function rowName(index: number): string {
  return index < 26 ? String.fromCharCode(65 + index) : rowName(Math.floor(index / 26) - 1) + rowName(index % 26);
}

function chunk<T>(items: T[], size: number): T[][] {
  return Array.from({ length: Math.ceil(items.length / size) }, (_, i) => items.slice(i * size, (i + 1) * size));
}

/** Rows in front of a stage: VIP first. Concert rows are curved, conference rows have an aisle. */
function stageLayout(vip: Seat[], standard: Seat[], curved: boolean): SeatLayout {
  const total = vip.length + standard.length;
  const columns = Math.min(20, Math.max(8, Math.ceil(Math.sqrt(total * 2.4))));
  const aisle = curved ? 0 : PITCH;
  const width = columns * PITCH + aisle + MARGIN * 2;
  const stageHeight = 64;
  const curve = curved ? 34 : 0;
  const top = stageHeight + 56;
  const seats: PlacedSeat[] = [];
  const rowLabels: SeatLayout['rowLabels'] = [];
  let y = top;
  let rowIndex = 0;

  for (const [groupIndex, group] of [vip, standard].entries()) {
    if (group.length === 0) continue;
    if (groupIndex === 1 && vip.length > 0) y += 20;
    for (const row of chunk(group, columns)) {
      const start = width / 2 - (row.length * PITCH + aisle) / 2 + PITCH / 2;
      const name = rowName(rowIndex++);
      row.forEach((seat, i) => {
        const x = start + i * PITCH + (i >= row.length / 2 ? aisle : 0);
        const distance = (x - width / 2) / (width / 2);
        // Seats at the sides sit closer to the stage, like an amphitheatre.
        seats.push({ seat, row: name, x, y: y + curve * (1 - distance * distance) - curve });
      });
      const edge = (start - width / 2) / (width / 2);
      rowLabels.push({ text: name, x: start - PITCH * 0.8, y: y - curve * edge * edge });
      y += PITCH;
    }
  }
  const venueWidth = Math.min(width * 0.72, 460);
  return { width, height: y + 10, seats, rowLabels, venue: { x: (width - venueWidth) / 2, y: 14, width: venueWidth, height: stageHeight } };
}

/** Stands around a pitch: VIP in the main stand, standard seats on the other three sides. */
function matchLayout(vip: Seat[], standard: Seat[]): SeatLayout {
  const columns = Math.min(22, Math.max(12, Math.ceil(Math.sqrt((vip.length + standard.length) * 2))));
  const sideColumns = standard.length > 40 ? Math.min(4, Math.max(2, Math.round(standard.length / 50))) : 0;
  const sideRows = 7;
  const sideTotal = sideColumns * sideRows;
  const left = standard.slice(0, sideTotal);
  const right = standard.slice(sideTotal, sideTotal * 2);
  const bottom = standard.slice(sideTotal * 2);

  const sideWidth = sideColumns * PITCH + (sideColumns ? 20 : 0);
  const fieldWidth = Math.max(300, columns * PITCH - sideWidth * 2);
  const width = fieldWidth + sideWidth * 2 + MARGIN * 2;
  const seats: PlacedSeat[] = [];
  const rowLabels: SeatLayout['rowLabels'] = [];
  let rowIndex = 0;

  const addRows = (group: Seat[], startY: number): number => {
    let y = startY;
    for (const row of chunk(group, columns)) {
      const start = width / 2 - ((row.length - 1) * PITCH) / 2;
      const name = rowName(rowIndex++);
      row.forEach((seat, i) => seats.push({ seat, row: name, x: start + i * PITCH, y }));
      rowLabels.push({ text: name, x: start - PITCH * 0.8, y });
      y += PITCH;
    }
    return y;
  };

  const fieldTop = addRows(vip, 30) + (vip.length ? 8 : 0);
  const fieldHeight = sideRows * PITCH;
  for (const [side, group] of [left, right].entries()) {
    const startX = side === 0 ? MARGIN + PITCH / 2 : width - MARGIN - sideWidth + 20 + PITCH / 2;
    chunk(group, sideColumns || 1).forEach((row, r) => {
      const name = rowName(rowIndex++);
      row.forEach((seat, i) => seats.push({ seat, row: name, x: startX + i * PITCH, y: fieldTop + PITCH / 2 + r * PITCH }));
      rowLabels.push({
        text: name,
        x: side === 0 ? startX - PITCH * 0.8 : startX + row.length * PITCH - PITCH * 0.2,
        y: fieldTop + PITCH / 2 + r * PITCH,
      });
    });
  }
  const bottomY = addRows(bottom, fieldTop + fieldHeight + 30);
  return {
    width,
    height: bottomY + 6,
    seats,
    rowLabels,
    venue: { x: (width - fieldWidth) / 2, y: fieldTop, width: fieldWidth, height: fieldHeight },
  };
}

export function buildSeatLayout(type: EventType, seats: Seat[]): SeatLayout {
  const vip = seats.filter((seat) => seat.category === 'VIP').sort(byNumber);
  const standard = seats.filter((seat) => seat.category === 'Standard').sort(byNumber);
  return type === 'Match' ? matchLayout(vip, standard) : stageLayout(vip, standard, type === 'Concert');
}

export type Direction = 'ArrowLeft' | 'ArrowRight' | 'ArrowUp' | 'ArrowDown';

/** Nearest seat in the given direction, used for arrow-key navigation. */
export function nextSeat(placed: PlacedSeat[], from: PlacedSeat, direction: Direction): PlacedSeat | undefined {
  const horizontal = direction === 'ArrowLeft' || direction === 'ArrowRight';
  const sign = direction === 'ArrowLeft' || direction === 'ArrowUp' ? -1 : 1;
  let best: PlacedSeat | undefined;
  let bestScore = Infinity;
  for (const candidate of placed) {
    const dx = candidate.x - from.x;
    const dy = candidate.y - from.y;
    const along = (horizontal ? dx : dy) * sign;
    const across = Math.abs(horizontal ? dy : dx);
    if (along < 6 || across > along * 1.5) continue;
    const score = along + across * 2.5;
    if (score < bestScore) [best, bestScore] = [candidate, score];
  }
  return best;
}
