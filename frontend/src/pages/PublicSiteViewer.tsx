import React, { useEffect, useState } from 'react';
import { api } from '../api/client';
import { PublishedWebsiteDto } from '../types/builder';
import { BlockRenderer } from '../components/builder/BlockRenderer';

interface PublicSiteViewerProps {
  subdomain: string;
}

export const PublicSiteViewer: React.FC<PublicSiteViewerProps> = ({ subdomain }) => {
  const [site, setSite] = useState<PublishedWebsiteDto | null>(null);
  const [activeSlug, setActiveSlug] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api.publicSites
      .getBySubdomain(subdomain)
      .then((res) => {
        setSite(res);
        const home = res.pages.find((p) => p.isHomePage) ?? res.pages[0];
        setActiveSlug(home?.slug ?? null);
      })
      .catch((err) => setError(err instanceof Error ? err.message : 'Site not found.'));
  }, [subdomain]);

  if (error) {
    return (
      <div className="min-h-screen bg-slate-950 text-white flex items-center justify-center p-6">
        <div className="text-center">
          <h1 className="text-2xl font-bold mb-2">Site Not Found</h1>
          <p className="text-slate-400 text-sm">{error}</p>
        </div>
      </div>
    );
  }

  if (!site) {
    return (
      <div className="min-h-screen bg-slate-950 text-slate-300 flex items-center justify-center">
        Loading published website...
      </div>
    );
  }

  const page = site.pages.find((p) => p.slug === activeSlug) ?? site.pages[0];

  return (
    <div
      style={{
        backgroundColor: site.theme.backgroundColor,
        color: site.theme.textColor,
        fontFamily: site.theme.fontFamily,
        minHeight: '100vh'
      }}
    >
      <div className="bg-slate-900 text-slate-200 text-xs px-4 py-2 flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-3">
          <strong className="text-white">{site.name}</strong>
          <span className="px-2 py-0.5 rounded-full bg-emerald-500/20 text-emerald-300">
            v{site.version} • Redis {site.servedFromCache ? 'HIT' : 'MISS'}
          </span>
        </div>
        {site.pages.length > 1 && (
          <div className="flex gap-2">
            {site.pages.map((p) => (
              <button
                key={p.id}
                onClick={() => setActiveSlug(p.slug)}
                className={`px-2 py-0.5 rounded ${
                  p.slug === page?.slug ? 'bg-blue-600 text-white' : 'hover:bg-slate-800'
                }`}
              >
                {p.title}
              </button>
            ))}
          </div>
        )}
      </div>

      {page?.blocks.map((block) => (
        <BlockRenderer key={block.id} block={block} theme={site.theme} />
      ))}
    </div>
  );
};
