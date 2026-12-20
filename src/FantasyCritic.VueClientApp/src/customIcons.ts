import type { IconDefinition, IconName } from '@fortawesome/fontawesome-svg-core';

// Icons Font Awesome's free set doesn't have, drawn to match it. Pass one as a font-awesome-icon's icon.
function customIcon(name: string, width: number, height: number, path: string): IconDefinition {
  return { prefix: 'fak', iconName: name as IconName, icon: [width, height, [], '', path] };
}

// A snake whose body runs the way a snake draft does: across, back, and across again.
export const snakeDraftIcon = customIcon(
  'snake-draft',
  520,
  404,
  'M8 42Q110 10 220 10H376A104 104 0 0 1 376 218H136A40 40 0 0 0 136 298H300C320 274 350 266 380 266C425 266 452 292 462 318L482 318L500 300A10 10 0 0 1 514 314L498 330L514 346A10 10 0 0 1 500 360L482 342L462 342C452 368 425 394 380 394C350 394 320 386 300 362H136A104 104 0 0 1 136 154H376A40 40 0 0 0 376 74H220Q110 74 8 42ZM412 306A16 16 0 1 0 380 306A16 16 0 1 0 412 306Z'
);

// The top arrow of Font Awesome's arrow-right-arrow-left, twice.
export const linearDraftIcon = customIcon(
  'linear-draft',
  512,
  544,
  'M502.6 150.6l-96 96c-12.5 12.5-32.8 12.5-45.3 0s-12.5-32.8 0-45.3L402.7 160 32 160c-17.7 0-32-14.3-32-32S14.3 96 32 96l370.7 0-41.4-41.4c-12.5-12.5-12.5-32.8 0-45.3s32.8-12.5 45.3 0l96 96c12.5 12.5 12.5 32.8 0 45.3zM502.6 438.6l-96 96c-12.5 12.5-32.8 12.5-45.3 0s-12.5-32.8 0-45.3L402.7 448 32 448c-17.7 0-32-14.3-32-32S14.3 384 32 384l370.7 0-41.4-41.4c-12.5-12.5-12.5-32.8 0-45.3s32.8-12.5 45.3 0l96 96c12.5 12.5 12.5 32.8 0 45.3z'
);
