import React, { useEffect, useState } from 'react';
import {
  Globe,
  Plus,
  Trash2,
  ExternalLink,
  Layers,
  LogOut,
  Sparkles,
  FileCode2,
  Edit3,
  Search,
  X,
  RefreshCw
} from 'lucide-react';
import { api } from '../../api/client';
import { UserDto, WebsiteDetail, WebsiteSummary, WebsiteTemplate } from '../../types/builder';
import { FALLBACK_TEMPLATES } from '../../data/blockPalette';

interface WebsiteDashboardProps {
  user: UserDto;
  onOpenWebsite: (site: WebsiteDetail) => void;
  onLogout: () => void;
}

export const WebsiteDashboard: React.FC<WebsiteDashboardProps> = ({
  user,
  onOpenWebsite,
  onLogout
}) => {
  const [websites, setWebsites] = useState<WebsiteSummary[]>([]);
  const [templates, setTemplates] = useState<WebsiteTemplate[]>([]);
  const [loading, setLoading] = useState(true);
  const [showCreate, setShowCreate] = useState(false);
  const [selectedTemplateId, setSelectedTemplateId] = useState<string | null>(null);
  const [name, setName] = useState('');
  const [subdomain, setSubdomain] = useState('');
  const [description, setDescription] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [searching, setSearching] = useState(false);
  const [searchEngine, setSearchEngine] = useState<string | null>(null);
  const [searchResultSites, setSearchResultSites] = useState<WebsiteSummary[] | null>(null);

  const loadData = async () => {
    setLoading(true);
    try {
      const [siteList, tplList] = await Promise.all([
        api.websites.list(),
        api.templates.list().catch(() => FALLBACK_TEMPLATES)
      ]);
      setWebsites(siteList);
      setTemplates(tplList.length > 0 ? tplList : FALLBACK_TEMPLATES);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load dashboard.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setCreating(true);
    setError(null);
    try {
      const created = selectedTemplateId
        ? await api.templates.createWebsite(selectedTemplateId, { name, subdomain, description })
        : await api.websites.create({ name, subdomain, description });
      onOpenWebsite(created);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not create website.');
    } finally {
      setCreating(false);
    }
  };

  const handleOpen = async (id: string) => {
    try {
      const detail = await api.websites.getById(id);
      onOpenWebsite(detail);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not load website.');
    }
  };

  const handleDelete = async (id: string, siteName: string) => {
    if (!confirm(`Delete "${siteName}" permanently?`)) return;
    try {
      await api.websites.delete(id);
      setWebsites((prev) => prev.filter((w) => w.id !== id));
      setSearchResultSites((prev) => (prev ? prev.filter((w) => w.id !== id) : null));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed.');
    }
  };

  const handleSearch = async (e: React.FormEvent) => {
    e.preventDefault();
    const trimmed = searchQuery.trim();
    if (!trimmed) {
      setSearchResultSites(null);
      setSearchEngine(null);
      return;
    }

    setSearching(true);
    setError(null);
    try {
      const res = await api.search.myWebsites(trimmed);
      setSearchEngine(res.engine);
      setSearchResultSites(
        res.hits.map((h) => ({
          id: h.id,
          name: h.name,
          subdomain: h.subdomain,
          description: h.description,
          status: h.status,
          pageCount: h.pageTitles.length,
          publishedVersion: h.publishedVersion,
          updatedAtUtc: h.updatedAtUtc
        }))
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Search failed.');
    } finally {
      setSearching(false);
    }
  };

  const displayedWebsites = searchResultSites ?? websites;

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100">
      <header className="border-b border-slate-800 bg-slate-900/70 backdrop-blur sticky top-0 z-20">
        <div className="max-w-7xl mx-auto px-6 h-16 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 rounded-xl bg-gradient-to-br from-blue-500 to-violet-600 flex items-center justify-center">
              <Layers className="w-5 h-5 text-white" />
            </div>
            <div>
              <span className="font-bold text-white text-lg">SiteForge</span>
              <span className="ml-2 text-xs px-2 py-0.5 rounded-full bg-blue-500/15 text-blue-300 border border-blue-500/30">
                .NET 8 DDD
              </span>
            </div>
          </div>

          <div className="flex items-center gap-4">
            <a
              href="/swagger"
              target="_blank"
              rel="noreferrer"
              className="text-xs font-medium px-3 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-200 flex items-center gap-1.5 transition"
            >
              <FileCode2 className="w-3.5 h-3.5 text-emerald-400" />
              Swagger API
            </a>
            <div className="text-right hidden sm:block">
              <div className="text-sm font-medium text-white">{user.fullName}</div>
              <div className="text-xs text-slate-400">{user.email}</div>
            </div>
            <button
              onClick={onLogout}
              className="p-2 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 transition"
              title="Sign Out"
            >
              <LogOut className="w-4 h-4" />
            </button>
          </div>
        </div>
      </header>

      <main className="max-w-7xl mx-auto px-6 py-10 space-y-10">
        {error && (
          <div className="p-4 rounded-xl bg-red-500/10 border border-red-500/30 text-red-300 text-sm">
            {error}
          </div>
        )}

        <section>
          <div className="flex flex-wrap items-center justify-between gap-4 mb-5">
            <div>
              <h2 className="text-2xl font-bold text-white">Your Websites</h2>
              <p className="text-sm text-slate-400">
                Manage drag-and-drop websites persisted in SQL Server, cached in Redis, and indexed in Elasticsearch.
              </p>
            </div>
            <button
              onClick={() => {
                setSelectedTemplateId(null);
                setShowCreate(true);
              }}
              className="px-4 py-2.5 bg-blue-600 hover:bg-blue-500 text-white font-semibold rounded-xl flex items-center gap-2 transition shadow-lg shadow-blue-600/20"
            >
              <Plus className="w-4 h-4" />
              New Blank Website
            </button>
          </div>

          <form onSubmit={handleSearch} className="flex flex-wrap items-center gap-2 mb-6">
            <div className="relative flex-1 min-w-[240px]">
              <Search className="w-4 h-4 text-slate-500 absolute left-3.5 top-3" />
              <input
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                placeholder="Full-text search across website names, subdomains & page block copy (Elasticsearch)..."
                className="w-full pl-10 pr-9 py-2.5 bg-slate-900 border border-slate-800 focus:border-blue-500 rounded-xl text-sm text-white focus:outline-none"
              />
              {searchQuery && (
                <button
                  type="button"
                  onClick={() => {
                    setSearchQuery('');
                    setSearchResultSites(null);
                    setSearchEngine(null);
                  }}
                  className="absolute right-3 top-2.5 text-slate-400 hover:text-white"
                >
                  <X className="w-4 h-4" />
                </button>
              )}
            </div>
            <button
              type="submit"
              disabled={searching}
              className="px-4 py-2.5 rounded-xl bg-slate-800 hover:bg-slate-700 text-sm font-medium text-white transition"
            >
              {searching ? 'Searching...' : 'Search'}
            </button>
            <button
              type="button"
              onClick={() => api.search.reindex().catch(() => undefined)}
              className="p-2.5 rounded-xl bg-slate-900 border border-slate-800 hover:border-slate-700 text-slate-400 hover:text-white transition"
              title="Reindex websites in Elasticsearch"
            >
              <RefreshCw className="w-4 h-4" />
            </button>
            {searchEngine && (
              <span className="text-xs px-2.5 py-1 rounded-lg bg-emerald-500/10 border border-emerald-500/30 text-emerald-300">
                {searchEngine}: {displayedWebsites.length} hit(s)
              </span>
            )}
          </form>

          {loading ? (
            <div className="grid grid-cols-1 md:grid-cols-3 gap-5">
              {[1, 2, 3].map((i) => (
                <div key={i} className="h-44 rounded-2xl bg-slate-900 border border-slate-800 animate-pulse" />
              ))}
            </div>
          ) : displayedWebsites.length === 0 ? (
            <div className="rounded-2xl border border-dashed border-slate-800 p-12 text-center bg-slate-900/40">
              <Globe className="w-10 h-10 text-slate-600 mx-auto mb-3" />
              <h3 className="text-lg font-semibold text-white mb-1">
                {searchResultSites ? 'No matching websites found' : 'No websites yet'}
              </h3>
              <p className="text-sm text-slate-400 mb-5">
                {searchResultSites
                  ? 'Try another search term or clear the search filter.'
                  : 'Start from scratch or clone a starter template below.'}
              </p>
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
              {displayedWebsites.map((site) => (
                <div
                  key={site.id}
                  className="bg-slate-900 border border-slate-800 hover:border-blue-500/50 rounded-2xl p-5 flex flex-col justify-between transition"
                >
                  <div>
                    <div className="flex items-start justify-between gap-3 mb-2">
                      <h3 className="font-bold text-white text-lg truncate">{site.name}</h3>
                      <span
                        className={`text-xs px-2.5 py-0.5 rounded-full font-medium ${
                          site.status === 'Published'
                            ? 'bg-emerald-500/15 text-emerald-300 border border-emerald-500/30'
                            : 'bg-amber-500/15 text-amber-300 border border-amber-500/30'
                        }`}
                      >
                        {site.status === 'Published' ? `Live v${site.publishedVersion}` : site.status}
                      </span>
                    </div>
                    <p className="text-xs font-mono text-blue-400 mb-2">/{site.subdomain}</p>
                    <p className="text-sm text-slate-400 line-clamp-2 mb-4">
                      {site.description || 'No description provided.'}
                    </p>
                  </div>

                  <div className="pt-4 border-t border-slate-800 flex items-center justify-between gap-2">
                    <button
                      onClick={() => handleOpen(site.id)}
                      className="flex-1 py-2 px-3 bg-blue-600 hover:bg-blue-500 text-white text-sm font-medium rounded-xl flex items-center justify-center gap-1.5 transition"
                    >
                      <Edit3 className="w-3.5 h-3.5" />
                      Open Studio
                    </button>
                    {site.status === 'Published' && (
                      <a
                        href={`/api/public/sites/${site.subdomain}/render`}
                        target="_blank"
                        rel="noreferrer"
                        className="p-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-emerald-400 transition"
                        title="View Published Live HTML"
                      >
                        <ExternalLink className="w-4 h-4" />
                      </a>
                    )}
                    <button
                      onClick={() => handleDelete(site.id, site.name)}
                      className="p-2 rounded-xl bg-slate-800 hover:bg-red-500/20 text-slate-400 hover:text-red-400 transition"
                      title="Delete Website"
                    >
                      <Trash2 className="w-4 h-4" />
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </section>

        <section>
          <div className="flex items-center gap-2 mb-5">
            <Sparkles className="w-5 h-5 text-violet-400" />
            <h2 className="text-xl font-bold text-white">Starter Templates</h2>
          </div>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-5">
            {templates.map((tpl) => (
              <div
                key={tpl.id}
                className="bg-slate-900 border border-slate-800 rounded-2xl overflow-hidden flex flex-col"
              >
                <div className="h-36 bg-slate-800 relative overflow-hidden">
                  <img src={tpl.thumbnailUrl} alt={tpl.name} className="w-full h-full object-cover opacity-85" />
                  <span className="absolute top-3 left-3 text-xs font-semibold px-2.5 py-1 rounded-full bg-slate-950/80 text-white">
                    {tpl.category}
                  </span>
                </div>
                <div className="p-5 flex-1 flex flex-col justify-between">
                  <div>
                    <h3 className="font-bold text-white mb-1">{tpl.name}</h3>
                    <p className="text-xs text-slate-400 mb-4">{tpl.description}</p>
                  </div>
                  <button
                    onClick={() => {
                      setSelectedTemplateId(tpl.id);
                      setName(`${tpl.name} Site`);
                      setSubdomain(`site-${Math.random().toString(36).slice(2, 7)}`);
                      setDescription(tpl.description);
                      setShowCreate(true);
                    }}
                    className="w-full py-2 bg-slate-800 hover:bg-violet-600 text-white text-sm font-medium rounded-xl transition"
                  >
                    Use Template
                  </button>
                </div>
              </div>
            ))}
          </div>
        </section>
      </main>

      {showCreate && (
        <div className="fixed inset-0 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <form
            onSubmit={handleCreate}
            className="bg-slate-900 border border-slate-800 rounded-2xl p-6 w-full max-w-md space-y-4 shadow-2xl"
          >
            <h3 className="text-lg font-bold text-white">
              {selectedTemplateId ? 'Create Website from Template' : 'Create New Website'}
            </h3>
            <div>
              <label className="block text-xs font-medium text-slate-300 mb-1">Website Name</label>
              <input
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="My Awesome Startup"
                className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-xl text-sm text-white"
              />
            </div>
            <div>
              <label className="block text-xs font-medium text-slate-300 mb-1">Subdomain</label>
              <input
                required
                value={subdomain}
                onChange={(e) => setSubdomain(e.target.value.toLowerCase().replace(/[^a-z0-9-]/g, ''))}
                placeholder="my-startup"
                className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-xl text-sm text-white font-mono"
              />
            </div>
            <div>
              <label className="block text-xs font-medium text-slate-300 mb-1">Description</label>
              <textarea
                rows={2}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                placeholder="What is this website about?"
                className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-xl text-sm text-white"
              />
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setShowCreate(false)}
                className="px-4 py-2 rounded-xl bg-slate-800 text-slate-300 text-sm"
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={creating}
                className="px-4 py-2 rounded-xl bg-blue-600 hover:bg-blue-500 text-white text-sm font-semibold"
              >
                {creating ? 'Creating...' : 'Create & Open Builder'}
              </button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};
