import en from './en.json';

/** Every UI string key. Adding a locale means adding a JSON file with the same keys. */
export type MessageKey = keyof typeof en;

const messages: Readonly<Record<MessageKey, string>> = en;

/** Returns true when a string is a known message key. */
export function isMessageKey(key: string): key is MessageKey {
  return Object.hasOwn(messages, key);
}

/**
 * Returns the UI text for a key, replacing `{name}` placeholders with values.
 * UI strings must never be hard-coded in components.
 */
export function t(key: MessageKey, values: Readonly<Record<string, string | number>> = {}): string {
  return messages[key].replace(/\{(\w+)\}/g, (placeholder, name: string) =>
    Object.hasOwn(values, name) ? String(values[name]) : placeholder,
  );
}
