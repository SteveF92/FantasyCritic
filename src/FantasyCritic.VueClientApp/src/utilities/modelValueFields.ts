// Computed properties for an Options API component whose v-model is an object: each reads one field of modelValue, and
// sets it by passing the change to the component's updateModelValue, which sends the whole object back.
export function modelValueFields<T>() {
  return function <K extends keyof T>(key: K) {
    return {
      get(this: { modelValue: T }): T[K] {
        return this.modelValue[key];
      },
      set(this: { updateModelValue(changes: Partial<T>): void }, value: T[K]): void {
        const changes: Partial<T> = {};
        changes[key] = value;
        this.updateModelValue(changes);
      }
    };
  };
}
