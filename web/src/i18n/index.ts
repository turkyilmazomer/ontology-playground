import en from './en.json';

/** Every UI string key. Adding a locale means adding a JSON file with the same keys. */
export type MessageKey = keyof typeof en;

const messages: Readonly<Record<MessageKey, string>> = en;

/** Returns the UI text for a key. UI strings must never be hard-coded in components. */
export function t(key: MessageKey): string {
  return messages[key];
}
