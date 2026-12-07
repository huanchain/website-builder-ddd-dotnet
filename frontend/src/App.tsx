import React, { useEffect, useState } from 'react';
import { api, getStoredToken, setStoredToken } from './api/client';
import { UserDto } from './types/builder';
import { useBuilderStore } from './store/useBuilderStore';
import { AuthModal } from './components/auth/AuthModal';
import { WebsiteDashboard } from './components/dashboard/WebsiteDashboard';
import { BuilderWorkspace } from './components/builder/BuilderWorkspace';
import { PublicSiteViewer } from './pages/PublicSiteViewer';
import { FALLBACK_TEMPLATES } from './data/blockPalette';

export const App: React.FC = () => {
  const [user, setUser] = useState<UserDto | null>(null);
  const [checkingAuth, setCheckingAuth] = useState(true);
  const { website, loadWebsite, closeWebsite } = useBuilderStore();

  const publicMatch = window.location.pathname.match(/^\/site\/([a-z0-9-]+)$/i);

  useEffect(() => {
    if (publicMatch) {
      setCheckingAuth(false);
      return;
    }

    const token = getStoredToken();
    if (!token) {
      setCheckingAuth(false);
      return;
    }

    api.auth
      .me()
      .then((me) => setUser(me))
      .catch(() => setStoredToken(null))
      .finally(() => setCheckingAuth(false));
  }, []);

  if (publicMatch) {
    return <PublicSiteViewer subdomain={publicMatch[1]} />;
  }

  const handleEnterOfflineSandbox = () => {
    const tpl = FALLBACK_TEMPLATES[0];
    loadWebsite(
      {
        id: 'local-sandbox-site',
        ownerId: 'local-user',
        name: 'My Sandbox Website',
        subdomain: 'my-sandbox',
        description: 'Interactive offline drag-and-drop website builder demo.',
        status: 'Draft',
        publishedVersion: 0,
        theme: tpl.theme,
        pages: [
          {
            id: 'local-home',
            websiteId: 'local-sandbox-site',
            title: 'Home',
            slug: 'home',
            isHomePage: true,
            orderIndex: 0,
            seo: { metaTitle: 'My Sandbox Website', metaDescription: 'Built with SiteForge' },
            blocks: tpl.defaultBlocks,
            updatedAtUtc: new Date().toISOString()
          }
        ],
        createdAtUtc: new Date().toISOString(),
        updatedAtUtc: new Date().toISOString()
      },
      true
    );
  };

  if (checkingAuth) {
    return (
      <div className="min-h-screen bg-slate-950 text-slate-300 flex items-center justify-center">
        Initializing SiteForge Studio...
      </div>
    );
  }

  if (website) {
    return <BuilderWorkspace />;
  }

  if (!user) {
    return (
      <AuthModal
        onAuthenticated={(u) => setUser(u)}
        onEnterOfflineSandbox={handleEnterOfflineSandbox}
      />
    );
  }

  return (
    <WebsiteDashboard
      user={user}
      onOpenWebsite={(detail) => loadWebsite(detail, false)}
      onLogout={() => {
        setStoredToken(null);
        closeWebsite();
        setUser(null);
      }}
    />
  );
};

export default App;
