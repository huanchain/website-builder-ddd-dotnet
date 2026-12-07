import React, { useEffect, useRef, useState } from 'react';
import {
  DndContext,
  DragEndEvent,
  DragOverlay,
  DragStartEvent,
  PointerSensor,
  closestCenter,
  useDroppable,
  useSensor,
  useSensors
} from '@dnd-kit/core';
import { SortableContext, useSortable, verticalListSortingStrategy } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import {
  ArrowLeft,
  ArrowUp,
  ArrowDown,
  Copy,
  Trash2,
  GripVertical,
  Monitor,
  Tablet,
  Smartphone,
  Undo2,
  Redo2,
  Save,
  Rocket,
  Eye,
  Layers,
  FileText,
  Palette,
  ExternalLink,
  CheckCircle2,
  Wifi,
  WifiOff
} from 'lucide-react';
import { useBuilderStore } from '../../store/useBuilderStore';
import { useWebsiteWebSocket } from '../../hooks/useWebsiteWebSocket';
import { BlockNode, BlockType, ThemeSettings } from '../../types/builder';
import { api, compileLocalHtml } from '../../api/client';
import { ComponentPalette } from './ComponentPalette';
import { PagesPanel } from './PagesPanel';
import { ThemePanel } from './ThemePanel';
import { BlockRenderer } from './BlockRenderer';
import { PropertyInspector } from './PropertyInspector';
import { PreviewModal } from './PreviewModal';

const SortableCanvasBlock: React.FC<{
  block: BlockNode;
  theme: ThemeSettings;
  isSelected: boolean;
  onSelect: () => void;
  onMoveUp: () => void;
  onMoveDown: () => void;
  onDuplicate: () => void;
  onDelete: () => void;
}> = ({ block, theme, isSelected, onSelect, onMoveUp, onMoveDown, onDuplicate, onDelete }) => {
  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({
    id: block.id
  });

  const style: React.CSSProperties = {
    transform: CSS.Transform.toString(transform),
    transition,
    opacity: isDragging ? 0.35 : 1
  };

  return (
    <div
      ref={setNodeRef}
      style={style}
      onClick={(e) => {
        e.stopPropagation();
        onSelect();
      }}
      className={`group relative transition-all cursor-pointer ${
        isSelected
          ? 'ring-2 ring-blue-500 ring-inset z-10'
          : 'hover:ring-1 hover:ring-blue-400/70 hover:ring-inset'
      }`}
    >
      <div
        className={`absolute top-2 right-2 z-20 flex items-center gap-1 px-1.5 py-1 rounded-lg bg-slate-900/95 text-white shadow-lg border border-slate-700 transition-opacity ${
          isSelected ? 'opacity-100' : 'opacity-0 group-hover:opacity-100'
        }`}
      >
        <span
          {...attributes}
          {...listeners}
          className="p-1 cursor-grab active:cursor-grabbing text-slate-300 hover:text-white"
          title="Drag to reorder"
        >
          <GripVertical className="w-3.5 h-3.5" />
        </span>
        <span className="text-[10px] font-bold uppercase tracking-wide text-blue-300 px-1">{block.type}</span>
        <button type="button" onClick={(e) => { e.stopPropagation(); onMoveUp(); }} className="p-1 hover:bg-slate-700 rounded" title="Move up">
          <ArrowUp className="w-3 h-3" />
        </button>
        <button type="button" onClick={(e) => { e.stopPropagation(); onMoveDown(); }} className="p-1 hover:bg-slate-700 rounded" title="Move down">
          <ArrowDown className="w-3 h-3" />
        </button>
        <button type="button" onClick={(e) => { e.stopPropagation(); onDuplicate(); }} className="p-1 hover:bg-slate-700 rounded" title="Duplicate">
          <Copy className="w-3 h-3" />
        </button>
        <button type="button" onClick={(e) => { e.stopPropagation(); onDelete(); }} className="p-1 hover:bg-red-600 rounded" title="Delete">
          <Trash2 className="w-3 h-3" />
        </button>
      </div>

      <BlockRenderer block={block} theme={theme} />
    </div>
  );
};

export const BuilderWorkspace: React.FC = () => {
  const {
    website,
    activePageId,
    selectedBlockId,
    viewport,
    blocks,
    past,
    future,
    isDirty,
    isOfflineSandbox,
    closeWebsite,
    setActivePage,
    selectBlock,
    setViewport,
    insertBlock,
    reorderBlocks,
    moveBlockStep,
    duplicateBlock,
    deleteBlock,
    updateBlockProp,
    updateBlockStyle,
    updateThemeLocal,
    applyRemoteBlocks,
    applyRemoteTheme,
    syncWebsiteFromServer,
    markSaved,
    undo,
    redo
  } = useBuilderStore();

  const [leftTab, setLeftTab] = useState<'components' | 'pages' | 'theme'>('components');
  const [draggingPaletteType, setDraggingPaletteType] = useState<BlockType | null>(null);
  const [saving, setSaving] = useState(false);
  const [publishing, setPublishing] = useState(false);
  const [toast, setToast] = useState<string | null>(null);
  const [previewHtml, setPreviewHtml] = useState<string | null>(null);
  const suppressNextBroadcastRef = useRef(false);

  const notify = (msg: string) => {
    setToast(msg);
    setTimeout(() => setToast(null), 3000);
  };

  const {
    status: wsStatus,
    connectionId: myConnectionId,
    collaborators,
    sendCursorSelect,
    sendLayoutDraft,
    sendThemeDraft
  } = useWebsiteWebSocket({
    websiteId: website?.id ?? null,
    enabled: Boolean(website && !isOfflineSandbox),
    onRemoteLayoutDraft: (pageId, remoteBlocks, actor) => {
      suppressNextBroadcastRef.current = true;
      applyRemoteBlocks(pageId, remoteBlocks);
      notify(`${actor} updated layout live`);
    },
    onRemoteThemeDraft: (remoteTheme, actor) => {
      applyRemoteTheme(remoteTheme);
      notify(`${actor} updated theme live`);
    },
    onServerEvent: (_type, message) => notify(message)
  });

  useEffect(() => {
    if (!website || isOfflineSandbox) return;
    sendCursorSelect(selectedBlockId);
  }, [selectedBlockId, website?.id, isOfflineSandbox, sendCursorSelect]);

  useEffect(() => {
    if (!website || !activePageId || isOfflineSandbox || !isDirty) return;
    if (suppressNextBroadcastRef.current) {
      suppressNextBroadcastRef.current = false;
      return;
    }
    const timer = window.setTimeout(() => {
      sendLayoutDraft(activePageId, blocks);
    }, 250);
    return () => clearTimeout(timer);
  }, [blocks, activePageId, website?.id, isOfflineSandbox, isDirty, sendLayoutDraft]);

  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 6 } }));
  const { setNodeRef: setCanvasDropRef, isOver: isCanvasOver } = useDroppable({ id: 'canvas-dropzone' });

  if (!website) return null;

  const activePage = website.pages.find((p) => p.id === activePageId) ?? website.pages[0];
  const selectedBlock = blocks.find((b) => b.id === selectedBlockId) ?? null;

  const handleDragStart = (event: DragStartEvent) => {
    const data = event.active.data.current;
    if (data?.fromPalette) {
      setDraggingPaletteType(data.blockType as BlockType);
    }
  };

  const handleDragEnd = (event: DragEndEvent) => {
    setDraggingPaletteType(null);
    const { active, over } = event;
    if (!over) return;

    const data = active.data.current;
    if (data?.fromPalette) {
      const blockType = data.blockType as BlockType;
      if (over.id === 'canvas-dropzone') {
        insertBlock(blockType);
      } else {
        const targetIndex = blocks.findIndex((b) => b.id === over.id);
        insertBlock(blockType, targetIndex >= 0 ? targetIndex : undefined);
      }
      return;
    }

    if (active.id !== over.id && over.id !== 'canvas-dropzone') {
      reorderBlocks(String(active.id), String(over.id));
    }
  };

  const handleSave = async () => {
    if (!activePage) return;
    setSaving(true);
    try {
      if (!isOfflineSandbox) {
        await api.pages.updateLayout(website.id, activePage.id, blocks);
        await api.websites.updateTheme(website.id, website.theme);
      }
      markSaved();
      notify(isOfflineSandbox ? 'Saved in local sandbox!' : 'Saved to SQL Server & synced cache!');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Save failed.');
    } finally {
      setSaving(false);
    }
  };

  const handlePublish = async () => {
    if (!activePage) return;
    setPublishing(true);
    try {
      if (isOfflineSandbox) {
        markSaved();
        notify('Sandbox mode: use Preview & Export HTML to download your live site!');
      } else {
        await api.pages.updateLayout(website.id, activePage.id, blocks);
        await api.websites.updateTheme(website.id, website.theme);
        const published = await api.websites.publish(website.id);
        syncWebsiteFromServer(published);
        notify(`Published v${published.publishedVersion}! Cached in Redis at /api/public/sites/${published.subdomain}/render`);
      }
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Publish failed.');
    } finally {
      setPublishing(false);
    }
  };

  const handlePreview = async () => {
    if (!isOfflineSandbox && activePage && !isDirty) {
      try {
        const res = await api.websites.exportHtml(website.id, activePage.slug);
        setPreviewHtml(res.html);
        return;
      } catch {
        // fall through to local compiler
      }
    }
    setPreviewHtml(compileLocalHtml(website.name, website.theme, blocks));
  };

  const handleAddPage = async (title: string, slug: string) => {
    if (isOfflineSandbox) {
      const fakePage = {
        id: `page-${Date.now()}`,
        websiteId: website.id,
        title,
        slug,
        isHomePage: false,
        orderIndex: website.pages.length,
        seo: { metaTitle: title, metaDescription: website.description },
        blocks: [],
        updatedAtUtc: new Date().toISOString()
      };
      syncWebsiteFromServer({ ...website, pages: [...website.pages, fakePage] });
      setActivePage(fakePage.id);
      return;
    }

    const page = await api.pages.add(website.id, { title, slug });
    const refreshed = await api.websites.getById(website.id);
    syncWebsiteFromServer(refreshed);
    setActivePage(page.id);
    notify(`Page "/${slug}" added.`);
  };

  const handleDeletePage = async (pageId: string) => {
    if (isOfflineSandbox) {
      const remaining = website.pages.filter((p) => p.id !== pageId);
      if (remaining.length === 0) return;
      syncWebsiteFromServer({ ...website, pages: remaining });
      return;
    }

    await api.pages.delete(website.id, pageId);
    const refreshed = await api.websites.getById(website.id);
    syncWebsiteFromServer(refreshed);
    notify('Page deleted.');
  };

  const canvasWidth =
    viewport === 'mobile' ? 'max-w-[390px]' : viewport === 'tablet' ? 'max-w-[768px]' : 'max-w-[1160px]';

  return (
    <DndContext
      sensors={sensors}
      collisionDetection={closestCenter}
      onDragStart={handleDragStart}
      onDragEnd={handleDragEnd}
    >
      <div className="h-screen flex flex-col bg-slate-950 text-slate-100 overflow-hidden">
        {/* Top Toolbar */}
        <header className="h-14 px-4 border-b border-slate-800 bg-slate-900 flex items-center justify-between gap-3 shrink-0">
          <div className="flex items-center gap-3 min-w-0">
            <button
              onClick={closeWebsite}
              className="p-2 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 transition"
              title="Back to Dashboard"
            >
              <ArrowLeft className="w-4 h-4" />
            </button>
            <div className="min-w-0">
              <div className="flex items-center gap-2">
                <h1 className="font-bold text-sm text-white truncate">{website.name}</h1>
                <span className="text-[11px] font-mono text-blue-400 hidden sm:inline">/{website.subdomain}</span>
                {isDirty && (
                  <span className="text-[10px] px-2 py-0.5 rounded-full bg-amber-500/20 text-amber-300">Unsaved</span>
                )}
              </div>
              <div className="text-[11px] text-slate-400">
                Page: <strong className="text-slate-200">{activePage?.title}</strong> (/{activePage?.slug})
              </div>
            </div>
          </div>

          {/* Viewport Switcher & Undo/Redo */}
          <div className="hidden md:flex items-center gap-2">
            <div className="flex bg-slate-950 p-1 rounded-xl border border-slate-800">
              {(
                [
                  ['desktop', Monitor],
                  ['tablet', Tablet],
                  ['mobile', Smartphone]
                ] as const
              ).map(([mode, Icon]) => (
                <button
                  key={mode}
                  onClick={() => setViewport(mode)}
                  className={`p-1.5 rounded-lg transition ${
                    viewport === mode ? 'bg-blue-600 text-white' : 'text-slate-400 hover:text-white'
                  }`}
                  title={`${mode} viewport`}
                >
                  <Icon className="w-4 h-4" />
                </button>
              ))}
            </div>

            <div className="flex items-center gap-1 ml-2">
              <button
                onClick={undo}
                disabled={past.length === 0}
                className="p-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 disabled:opacity-35 text-slate-200"
                title="Undo"
              >
                <Undo2 className="w-4 h-4" />
              </button>
              <button
                onClick={redo}
                disabled={future.length === 0}
                className="p-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 disabled:opacity-35 text-slate-200"
                title="Redo"
              >
                <Redo2 className="w-4 h-4" />
              </button>
            </div>
          </div>

          {/* Actions */}
          <div className="flex items-center gap-2">
            {!isOfflineSandbox && (
              <div
                className={`hidden xl:flex items-center gap-1.5 px-2.5 py-1 rounded-lg border text-[11px] font-medium ${
                  wsStatus === 'connected'
                    ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-300'
                    : 'bg-slate-800 border-slate-700 text-slate-400'
                }`}
                title={
                  collaborators.length > 0
                    ? `Online: ${collaborators.map((c) => c.displayName).join(', ')}`
                    : 'WebSocket live collaboration'
                }
              >
                {wsStatus === 'connected' ? (
                  <>
                    <Wifi className="w-3.5 h-3.5 text-emerald-400" />
                    <span>Live • {Math.max(1, collaborators.length)} online</span>
                  </>
                ) : (
                  <>
                    <WifiOff className="w-3.5 h-3.5" />
                    <span>{wsStatus === 'connecting' ? 'Connecting...' : 'Offline'}</span>
                  </>
                )}
              </div>
            )}
            <button
              onClick={handlePreview}
              className="px-3 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-xs font-medium text-white flex items-center gap-1.5 transition"
            >
              <Eye className="w-3.5 h-3.5" />
              <span className="hidden sm:inline">Preview &amp; HTML</span>
            </button>
            <button
              onClick={handleSave}
              disabled={saving}
              className="px-3 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 border border-slate-700 text-xs font-semibold text-white flex items-center gap-1.5 transition"
            >
              <Save className="w-3.5 h-3.5 text-blue-400" />
              {saving ? 'Saving...' : 'Save'}
            </button>
            <button
              onClick={handlePublish}
              disabled={publishing}
              className="px-3.5 py-1.5 rounded-lg bg-emerald-600 hover:bg-emerald-500 text-xs font-semibold text-white flex items-center gap-1.5 shadow-lg shadow-emerald-600/20 transition"
            >
              <Rocket className="w-3.5 h-3.5" />
              {publishing ? 'Publishing...' : 'Publish'}
            </button>
            {website.status === 'Published' && !isOfflineSandbox && (
              <a
                href={`/api/public/sites/${website.subdomain}/render`}
                target="_blank"
                rel="noreferrer"
                className="p-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-emerald-400"
                title="Open Published Live Site"
              >
                <ExternalLink className="w-4 h-4" />
              </a>
            )}
          </div>
        </header>

        {toast && (
          <div className="fixed bottom-5 right-5 z-50 px-4 py-2.5 rounded-xl bg-slate-900 border border-emerald-500/40 text-emerald-300 text-xs font-medium shadow-2xl flex items-center gap-2">
            <CheckCircle2 className="w-4 h-4 shrink-0" />
            {toast}
          </div>
        )}

        {/* Main 3-Column Studio */}
        <div className="flex-1 flex overflow-hidden">
          {/* Left Panel */}
          <aside className="w-72 border-r border-slate-800 bg-slate-900/70 flex flex-col shrink-0">
            <div className="grid grid-cols-3 border-b border-slate-800 p-1.5 gap-1">
              {(
                [
                  ['components', 'Blocks', Layers],
                  ['pages', 'Pages', FileText],
                  ['theme', 'Theme', Palette]
                ] as const
              ).map(([tabId, label, Icon]) => (
                <button
                  key={tabId}
                  onClick={() => setLeftTab(tabId)}
                  className={`py-2 rounded-lg text-xs font-medium flex items-center justify-center gap-1.5 transition ${
                    leftTab === tabId ? 'bg-blue-600 text-white' : 'text-slate-400 hover:text-white'
                  }`}
                >
                  <Icon className="w-3.5 h-3.5" />
                  {label}
                </button>
              ))}
            </div>

            <div className="flex-1 overflow-y-auto p-3.5">
              {leftTab === 'components' && <ComponentPalette onQuickAdd={(type) => insertBlock(type)} />}
              {leftTab === 'pages' && (
                <PagesPanel
                  pages={website.pages}
                  activePageId={activePageId}
                  onSelectPage={setActivePage}
                  onAddPage={handleAddPage}
                  onDeletePage={handleDeletePage}
                />
              )}
              {leftTab === 'theme' && (
                <ThemePanel
                  theme={website.theme}
                  onChange={(nextTheme) => {
                    updateThemeLocal(nextTheme);
                    if (!isOfflineSandbox) {
                      sendThemeDraft(nextTheme);
                    }
                  }}
                />
              )}
            </div>
          </aside>

          {/* Center Drag-and-Drop Canvas */}
          <main
            onClick={() => selectBlock(null)}
            className="flex-1 overflow-y-auto p-6 md:p-8 canvas-grid-bg"
          >
            <div
              ref={setCanvasDropRef}
              style={{
                backgroundColor: website.theme.backgroundColor,
                color: website.theme.textColor,
                fontFamily: website.theme.fontFamily
              }}
              className={`mx-auto min-h-[760px] rounded-2xl shadow-2xl overflow-hidden transition-all border-2 ${canvasWidth} ${
                isCanvasOver ? 'border-blue-500 ring-4 ring-blue-500/20' : 'border-slate-700/60'
              }`}
            >
              {blocks.length === 0 ? (
                <div className="h-[640px] flex flex-col items-center justify-center text-center p-10 opacity-75">
                  <div className="w-16 h-16 rounded-2xl border-2 border-dashed border-blue-500/50 flex items-center justify-center mb-4">
                    <Layers className="w-8 h-8 text-blue-500" />
                  </div>
                  <h3 className="text-xl font-bold mb-2">Drop Website Blocks Here</h3>
                  <p className="text-sm max-w-md opacity-80">
                    Drag a Navbar, Hero, Features Grid, Pricing Table, or Footer from the left palette onto this canvas to compose your website.
                  </p>
                </div>
              ) : (
                <SortableContext items={blocks.map((b) => b.id)} strategy={verticalListSortingStrategy}>
                  {blocks.map((block) => {
                    const peer = collaborators.find(
                      (c) => c.connectionId !== myConnectionId && c.selectedBlockId === block.id
                    );
                    return (
                      <div key={block.id} className="relative">
                        {peer && (
                          <span className="absolute top-2 left-2 z-20 px-2 py-0.5 rounded-full bg-violet-600 text-white text-[10px] font-semibold shadow">
                            {peer.displayName} editing
                          </span>
                        )}
                        <SortableCanvasBlock
                          block={block}
                          theme={website.theme}
                          isSelected={block.id === selectedBlockId}
                          onSelect={() => selectBlock(block.id)}
                          onMoveUp={() => moveBlockStep(block.id, 'up')}
                          onMoveDown={() => moveBlockStep(block.id, 'down')}
                          onDuplicate={() => duplicateBlock(block.id)}
                          onDelete={() => deleteBlock(block.id)}
                        />
                      </div>
                    );
                  })}
                </SortableContext>
              )}
            </div>
          </main>

          {/* Right Property Inspector */}
          <aside className="w-80 border-l border-slate-800 bg-slate-900/70 overflow-y-auto p-4 shrink-0 hidden lg:block">
            <PropertyInspector
              block={selectedBlock}
              onUpdateProp={(key, val) => selectedBlock && updateBlockProp(selectedBlock.id, key, val)}
              onUpdateStyle={(key, val) => selectedBlock && updateBlockStyle(selectedBlock.id, key, val)}
            />
          </aside>
        </div>
      </div>

      <DragOverlay>
        {draggingPaletteType ? (
          <div className="px-4 py-2.5 rounded-xl bg-blue-600 text-white text-xs font-bold shadow-2xl border border-blue-400">
            Drop to insert {draggingPaletteType} block
          </div>
        ) : null}
      </DragOverlay>

      {previewHtml && (
        <PreviewModal siteName={website.name} html={previewHtml} onClose={() => setPreviewHtml(null)} />
      )}
    </DndContext>
  );
};
