import React, { useState } from 'react';
import { FileText, Home, Plus, Trash2 } from 'lucide-react';
import { PageDto } from '../../types/builder';

interface PagesPanelProps {
  pages: PageDto[];
  activePageId: string | null;
  onSelectPage: (pageId: string) => void;
  onAddPage: (title: string, slug: string) => Promise<void>;
  onDeletePage: (pageId: string) => Promise<void>;
}

export const PagesPanel: React.FC<PagesPanelProps> = ({
  pages,
  activePageId,
  onSelectPage,
  onAddPage,
  onDeletePage
}) => {
  const [title, setTitle] = useState('');
  const [slug, setSlug] = useState('');
  const [adding, setAdding] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) return;
    setAdding(true);
    try {
      const normalizedSlug = (slug || title)
        .trim()
        .toLowerCase()
        .replace(/[^a-z0-9]+/g, '-')
        .replace(/^-|-$/g, '');
      await onAddPage(title.trim(), normalizedSlug || 'page');
      setTitle('');
      setSlug('');
    } finally {
      setAdding(false);
    }
  };

  return (
    <div className="space-y-4">
      <div className="space-y-1.5">
        {pages.map((page) => {
          const active = page.id === activePageId;
          return (
            <div
              key={page.id}
              onClick={() => onSelectPage(page.id)}
              className={`flex items-center justify-between px-3 py-2.5 rounded-xl border cursor-pointer transition ${
                active
                  ? 'bg-blue-600/20 border-blue-500 text-white'
                  : 'bg-slate-900 border-slate-800 text-slate-300 hover:border-slate-700'
              }`}
            >
              <div className="flex items-center gap-2 min-w-0">
                {page.isHomePage ? (
                  <Home className="w-4 h-4 text-blue-400 shrink-0" />
                ) : (
                  <FileText className="w-4 h-4 text-slate-400 shrink-0" />
                )}
                <div className="min-w-0">
                  <div className="text-xs font-semibold truncate">{page.title}</div>
                  <div className="text-[11px] font-mono text-slate-400 truncate">/{page.slug}</div>
                </div>
              </div>

              {pages.length > 1 && (
                <button
                  type="button"
                  onClick={(e) => {
                    e.stopPropagation();
                    onDeletePage(page.id);
                  }}
                  className="p-1 text-slate-500 hover:text-red-400 transition"
                  title="Delete Page"
                >
                  <Trash2 className="w-3.5 h-3.5" />
                </button>
              )}
            </div>
          );
        })}
      </div>

      <form onSubmit={handleSubmit} className="pt-4 border-t border-slate-800 space-y-2.5">
        <h4 className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Add New Page</h4>
        <input
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder="Page Title (e.g. Pricing)"
          className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-lg text-xs text-white"
        />
        <input
          value={slug}
          onChange={(e) => setSlug(e.target.value.toLowerCase().replace(/[^a-z0-9-]/g, ''))}
          placeholder="Slug (e.g. pricing)"
          className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-lg text-xs text-white font-mono"
        />
        <button
          type="submit"
          disabled={adding || !title.trim()}
          className="w-full py-2 bg-blue-600 hover:bg-blue-500 disabled:opacity-50 text-white text-xs font-semibold rounded-lg flex items-center justify-center gap-1.5 transition"
        >
          <Plus className="w-3.5 h-3.5" />
          {adding ? 'Adding...' : 'Add Page'}
        </button>
      </form>
    </div>
  );
};
