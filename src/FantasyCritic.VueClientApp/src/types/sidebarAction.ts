import type { RouteLocationRaw } from 'vue-router';

// One of the actions a sidebarLayout shows: a sidebarItem in the sidebar's markup, or a button in the phone's bar.
export interface SidebarAction {
  key: string;
  // A Font Awesome icon's name, Font Awesome icons stacked into one, an image of our own such as the Royale icon, or an
  // emoji such as a publisher's icon. A layer is moved and sized by its transform, such as 'shrink-8 right-6 down-5';
  // with a mask, the layer is the mask's icon with this one cut out of it, which leaves a gap around a badge laid over
  // the top. An image is only its shape, painted in the icon's colour like the others.
  icon: { fontAwesome: string } | { fontAwesomeLayers: { icon: string; transform?: string; mask?: string }[] } | { image: string } | { emoji: string };
  text: string;
  hoverText?: string;
  // Where it goes, the id of the modal it opens, or what it does.
  action: { to: RouteLocationRaw } | { modalId: string } | { onClick: () => void };
  // Shown but doing nothing, such as a draft pick while it's someone else's turn.
  disabled?: boolean;
  // Marked as wanting the user now, such as a draft pick on their turn.
  highlighted?: boolean;
}
