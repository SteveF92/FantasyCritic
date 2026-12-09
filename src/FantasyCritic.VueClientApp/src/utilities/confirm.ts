import { onScopeDispose } from 'vue';
import { useModal, type ColorVariant } from 'bootstrap-vue-next';

export interface ConfirmOptions {
  title?: string;
  okTitle?: string;
  okVariant?: ColorVariant;
  cancelTitle?: string;
}

export type Confirm = (message: string, options?: ConfirmOptions) => Promise<boolean>;

// Call from setup(): useModal reads the modal orchestrator that BApp provides.
export function useConfirm(): Confirm {
  const { create } = useModal();
  let openModal: ReturnType<typeof create> | null = null;
  // BApp holds the box, so going Back would leave it over the next page.
  onScopeDispose(() => openModal?.destroy());

  return async (message, options = {}) => {
    const modal = create({ body: message, ...options });
    openModal = modal;
    try {
      return (await modal.show()).ok === true;
    } finally {
      openModal = null;
      await modal.destroy();
    }
  };
}
