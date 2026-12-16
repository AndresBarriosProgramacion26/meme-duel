import ranks from '../../cards/web-rarity.json';
import type { Rarity } from '../gacha/catalog';

// Generated with the same scores as packs and Rust. No Markdown or game data in the renderer.
const grades = new Map<string, Rarity>();
for (const grade of ['R', 'SR', 'UR'] as const) {
  for (const id of ranks[grade]) grades.set(id, grade);
}

export function printRarity(id: string): Rarity {
  return grades.get(id) ?? 'N';
}
