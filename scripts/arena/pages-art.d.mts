import type { Plugin } from 'vite';
export function sha(bytes: Uint8Array): string;
export function webPictures(root: string): Map<string, string>;
export function webCoatings(root: string): Map<string, Buffer>;
export function publishedCoatings(root: string): Plugin;
export function publishedCards(root: string): Plugin;
