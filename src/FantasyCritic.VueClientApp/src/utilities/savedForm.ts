interface SavedFormEntry<T> {
  version: number;
  year: number;
  userID: string;
  form: T;
}

export interface SavedFormOptions {
  version: number;
  year: number;
  userID: string;
}

export interface SavedForm<T> {
  load(): T | null;
  save(form: T): void;
  clear(): void;
}

// A form in progress, kept in local storage so a refresh or a later visit can pick it up. What was saved is thrown away
// rather than used when it was saved by an older version of the form, for another year or by another user.
export function savedForm<T>(name: string, options: SavedFormOptions): SavedForm<T> {
  const key = `savedForm:${name}:${options.userID}`;

  function load(): T | null {
    const raw = localStorage.getItem(key);
    if (!raw) {
      return null;
    }

    let entry: SavedFormEntry<T>;
    try {
      entry = JSON.parse(raw) as SavedFormEntry<T>;
    } catch {
      localStorage.removeItem(key);
      return null;
    }

    if (entry.version !== options.version || entry.year !== options.year || entry.userID !== options.userID || !entry.form) {
      localStorage.removeItem(key);
      return null;
    }
    return entry.form;
  }

  function save(form: T): void {
    const entry: SavedFormEntry<T> = { version: options.version, year: options.year, userID: options.userID, form };
    localStorage.setItem(key, JSON.stringify(entry));
  }

  function clear(): void {
    localStorage.removeItem(key);
  }

  return { load, save, clear };
}
