/** Every group has two slots: the indexes of its items, then its title. */
export const isItemSlot = (slot: number) => slot % 2 === 0
