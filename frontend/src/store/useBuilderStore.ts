import { create } from 'zustand';
import { arrayMove } from '@dnd-kit/sortable';
import { BlockNode, BlockType, ThemeSettings, ViewportMode, WebsiteDetail } from '../types/builder';
import { createBlockInstance } from '../data/blockPalette';

interface BuilderState {
  website: WebsiteDetail | null;
  activePageId: string | null;
  selectedBlockId: string | null;
  viewport: ViewportMode;
  blocks: BlockNode[];
  past: BlockNode[][];
  future: BlockNode[][];
  isDirty: boolean;
  isOfflineSandbox: boolean;

  loadWebsite: (website: WebsiteDetail, isOfflineSandbox?: boolean) => void;
  closeWebsite: () => void;
  setActivePage: (pageId: string) => void;
  selectBlock: (blockId: string | null) => void;
  setViewport: (mode: ViewportMode) => void;

  insertBlock: (type: BlockType, index?: number) => void;
  reorderBlocks: (activeId: string, overId: string) => void;
  moveBlockStep: (blockId: string, direction: 'up' | 'down') => void;
  duplicateBlock: (blockId: string) => void;
  deleteBlock: (blockId: string) => void;
  updateBlockProp: (blockId: string, key: string, value: any) => void;
  updateBlockStyle: (blockId: string, key: string, value: string) => void;

  updateThemeLocal: (theme: ThemeSettings) => void;
  applyRemoteBlocks: (pageId: string, blocks: BlockNode[]) => void;
  applyRemoteTheme: (theme: ThemeSettings) => void;
  syncWebsiteFromServer: (website: WebsiteDetail) => void;
  markSaved: () => void;

  undo: () => void;
  redo: () => void;
}

const cloneBlocks = (blocks: BlockNode[]): BlockNode[] => JSON.parse(JSON.stringify(blocks));

export const useBuilderStore = create<BuilderState>((set, get) => ({
  website: null,
  activePageId: null,
  selectedBlockId: null,
  viewport: 'desktop',
  blocks: [],
  past: [],
  future: [],
  isDirty: false,
  isOfflineSandbox: false,

  loadWebsite: (website, isOfflineSandbox = false) => {
    const firstPage = website.pages.find((p) => p.isHomePage) ?? website.pages[0];
    set({
      website,
      activePageId: firstPage?.id ?? null,
      blocks: cloneBlocks(firstPage?.blocks ?? []),
      selectedBlockId: null,
      past: [],
      future: [],
      isDirty: false,
      isOfflineSandbox
    });
  },

  closeWebsite: () =>
    set({
      website: null,
      activePageId: null,
      selectedBlockId: null,
      blocks: [],
      past: [],
      future: [],
      isDirty: false
    }),

  setActivePage: (pageId) => {
    const { website, activePageId, blocks } = get();
    if (!website) return;

    const updatedPages = website.pages.map((p) =>
      p.id === activePageId ? { ...p, blocks: cloneBlocks(blocks) } : p
    );
    const nextPage = updatedPages.find((p) => p.id === pageId);
    if (!nextPage) return;

    set({
      website: { ...website, pages: updatedPages },
      activePageId: nextPage.id,
      blocks: cloneBlocks(nextPage.blocks),
      selectedBlockId: null,
      past: [],
      future: []
    });
  },

  selectBlock: (blockId) => set({ selectedBlockId: blockId }),
  setViewport: (viewport) => set({ viewport }),

  insertBlock: (type, index) => {
    const { blocks, past } = get();
    const newBlock = createBlockInstance(type);
    const next = [...blocks];
    if (index === undefined || index < 0 || index > next.length) {
      next.push(newBlock);
    } else {
      next.splice(index, 0, newBlock);
    }

    set({
      past: [...past.slice(-29), cloneBlocks(blocks)],
      future: [],
      blocks: next,
      selectedBlockId: newBlock.id,
      isDirty: true
    });
  },

  reorderBlocks: (activeId, overId) => {
    const { blocks, past } = get();
    const oldIndex = blocks.findIndex((b) => b.id === activeId);
    const newIndex = blocks.findIndex((b) => b.id === overId);
    if (oldIndex === -1 || newIndex === -1 || oldIndex === newIndex) return;

    set({
      past: [...past.slice(-29), cloneBlocks(blocks)],
      future: [],
      blocks: arrayMove(blocks, oldIndex, newIndex),
      isDirty: true
    });
  },

  moveBlockStep: (blockId, direction) => {
    const { blocks, past } = get();
    const idx = blocks.findIndex((b) => b.id === blockId);
    if (idx === -1) return;
    const target = direction === 'up' ? idx - 1 : idx + 1;
    if (target < 0 || target >= blocks.length) return;

    set({
      past: [...past.slice(-29), cloneBlocks(blocks)],
      future: [],
      blocks: arrayMove(blocks, idx, target),
      isDirty: true
    });
  },

  duplicateBlock: (blockId) => {
    const { blocks, past } = get();
    const idx = blocks.findIndex((b) => b.id === blockId);
    if (idx === -1) return;
    const copy: BlockNode = {
      ...JSON.parse(JSON.stringify(blocks[idx])),
      id: `${blocks[idx].type}-${Math.random().toString(36).slice(2, 10)}`
    };
    const next = [...blocks];
    next.splice(idx + 1, 0, copy);
    set({
      past: [...past.slice(-29), cloneBlocks(blocks)],
      future: [],
      blocks: next,
      selectedBlockId: copy.id,
      isDirty: true
    });
  },

  deleteBlock: (blockId) => {
    const { blocks, past, selectedBlockId } = get();
    set({
      past: [...past.slice(-29), cloneBlocks(blocks)],
      future: [],
      blocks: blocks.filter((b) => b.id !== blockId),
      selectedBlockId: selectedBlockId === blockId ? null : selectedBlockId,
      isDirty: true
    });
  },

  updateBlockProp: (blockId, key, value) => {
    const { blocks, past } = get();
    const next = blocks.map((b) =>
      b.id === blockId ? { ...b, props: { ...b.props, [key]: value } } : b
    );
    set({
      past: [...past.slice(-29), cloneBlocks(blocks)],
      future: [],
      blocks: next,
      isDirty: true
    });
  },

  updateBlockStyle: (blockId, key, value) => {
    const { blocks, past } = get();
    const next = blocks.map((b) =>
      b.id === blockId ? { ...b, styles: { ...b.styles, [key]: value } } : b
    );
    set({
      past: [...past.slice(-29), cloneBlocks(blocks)],
      future: [],
      blocks: next,
      isDirty: true
    });
  },

  updateThemeLocal: (theme) => {
    const { website } = get();
    if (!website) return;
    set({ website: { ...website, theme }, isDirty: true });
  },

  applyRemoteBlocks: (pageId, incomingBlocks) => {
    const { website, activePageId } = get();
    if (!website) return;
    const cloned = cloneBlocks(incomingBlocks);
    set({
      website: {
        ...website,
        pages: website.pages.map((p) => (p.id === pageId ? { ...p, blocks: cloned } : p))
      },
      blocks: activePageId === pageId ? cloned : get().blocks
    });
  },

  applyRemoteTheme: (theme) => {
    const { website } = get();
    if (!website) return;
    set({ website: { ...website, theme } });
  },

  syncWebsiteFromServer: (website) => {
    const { activePageId } = get();
    const page = website.pages.find((p) => p.id === activePageId) ?? website.pages[0];
    set({
      website,
      activePageId: page?.id ?? null,
      blocks: cloneBlocks(page?.blocks ?? []),
      isDirty: false
    });
  },

  markSaved: () => {
    const { website, activePageId, blocks } = get();
    if (!website) return;
    set({
      website: {
        ...website,
        pages: website.pages.map((p) =>
          p.id === activePageId ? { ...p, blocks: cloneBlocks(blocks) } : p
        )
      },
      isDirty: false
    });
  },

  undo: () => {
    const { past, blocks, future } = get();
    if (past.length === 0) return;
    const previous = past[past.length - 1];
    set({
      past: past.slice(0, -1),
      future: [cloneBlocks(blocks), ...future],
      blocks: previous,
      isDirty: true
    });
  },

  redo: () => {
    const { past, blocks, future } = get();
    if (future.length === 0) return;
    const next = future[0];
    set({
      past: [...past, cloneBlocks(blocks)],
      future: future.slice(1),
      blocks: next,
      isDirty: true
    });
  }
}));
