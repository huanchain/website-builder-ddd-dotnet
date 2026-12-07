import {
  AuthResponse,
  BlockNode,
  PageDto,
  PublishedWebsiteDto,
  ThemeSettings,
  UserDto,
  WebsiteDetail,
  WebsiteSearchResponse,
  WebsiteSummary,
  WebsiteTemplate
} from '../types/builder';

const API_BASE = import.meta.env.VITE_API_BASE_URL || '/api';

const TOKEN_STORAGE_KEY = 'siteforge_jwt_token';

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY);
}

export function setStoredToken(token: string | null) {
  if (token) {
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
  } else {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
  }
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(options.headers as Record<string, string>)
  };

  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const response = await fetch(`${API_BASE}${path}`, { ...options, headers });

  if (!response.ok) {
    let message = `Request failed (${response.status})`;
    try {
      const problem = await response.json();
      message = problem.detail || problem.title || message;
      if (problem.errors) {
        const firstErr = Object.values(problem.errors).flat()[0];
        if (typeof firstErr === 'string') message = firstErr;
      }
    } catch {
      // ignore non-JSON error
    }
    throw new Error(message);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

export const api = {
  auth: {
    register: (email: string, fullName: string, password: string) =>
      request<AuthResponse>('/auth/register', {
        method: 'POST',
        body: JSON.stringify({ email, fullName, password })
      }),
    login: (email: string, password: string) =>
      request<AuthResponse>('/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password })
      }),
    me: () => request<UserDto>('/auth/me')
  },
  websites: {
    list: () => request<WebsiteSummary[]>('/websites'),
    getById: (id: string) => request<WebsiteDetail>(`/websites/${id}`),
    create: (payload: {
      name: string;
      subdomain: string;
      description?: string;
      theme?: ThemeSettings;
      starterBlocks?: BlockNode[];
    }) =>
      request<WebsiteDetail>('/websites', {
        method: 'POST',
        body: JSON.stringify(payload)
      }),
    update: (id: string, payload: { name: string; subdomain: string; description?: string }) =>
      request<WebsiteDetail>(`/websites/${id}`, {
        method: 'PUT',
        body: JSON.stringify(payload)
      }),
    updateTheme: (id: string, theme: ThemeSettings) =>
      request<WebsiteDetail>(`/websites/${id}/theme`, {
        method: 'PUT',
        body: JSON.stringify(theme)
      }),
    publish: (id: string) =>
      request<WebsiteDetail>(`/websites/${id}/publish`, { method: 'POST' }),
    unpublish: (id: string) =>
      request<WebsiteDetail>(`/websites/${id}/unpublish`, { method: 'POST' }),
    exportHtml: (id: string, slug?: string) =>
      request<{ fileName: string; pageSlug: string; html: string }>(
        `/websites/${id}/export-html${slug ? `?slug=${encodeURIComponent(slug)}` : ''}`
      ),
    delete: (id: string) =>
      request<void>(`/websites/${id}`, { method: 'DELETE' })
  },
  pages: {
    add: (websiteId: string, payload: { title: string; slug: string; isHomePage?: boolean }) =>
      request<PageDto>(`/websites/${websiteId}/pages`, {
        method: 'POST',
        body: JSON.stringify(payload)
      }),
    updateLayout: (websiteId: string, pageId: string, blocks: BlockNode[]) =>
      request<PageDto>(`/websites/${websiteId}/pages/${pageId}/layout`, {
        method: 'PUT',
        body: JSON.stringify({ blocks })
      }),
    delete: (websiteId: string, pageId: string) =>
      request<void>(`/websites/${websiteId}/pages/${pageId}`, { method: 'DELETE' })
  },
  templates: {
    list: (category?: string) =>
      request<WebsiteTemplate[]>(`/templates${category ? `?category=${encodeURIComponent(category)}` : ''}`),
    createWebsite: (templateId: string, payload: { name: string; subdomain: string; description?: string }) =>
      request<WebsiteDetail>(`/templates/${templateId}/create-website`, {
        method: 'POST',
        body: JSON.stringify(payload)
      })
  },
  publicSites: {
    getBySubdomain: (subdomain: string) =>
      request<PublishedWebsiteDto>(`/public/sites/${encodeURIComponent(subdomain)}`)
  },
  search: {
    myWebsites: (q: string, page = 1, pageSize = 20) =>
      request<WebsiteSearchResponse>(
        `/search/websites?q=${encodeURIComponent(q)}&page=${page}&pageSize=${pageSize}`
      ),
    reindex: () => request<{ indexedCount: number; message: string }>('/search/reindex', { method: 'POST' })
  }
};

export function compileLocalHtml(siteName: string, theme: ThemeSettings, blocks: BlockNode[]): string {
  const esc = (s: unknown) =>
    String(s ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;');

  const body = blocks
    .map((b) => {
      switch (b.type) {
        case 'navbar':
          return `<header style="border-bottom:1px solid rgba(15,23,42,.1);padding:16px 24px;display:flex;justify-content:space-between;align-items:center;"><strong style="color:var(--primary);font-size:1.2rem;">${esc(b.props.brand)}</strong><a href="${esc(b.props.ctaUrl || '#')}" class="btn">${esc(b.props.ctaText)}</a></header>`;
        case 'hero':
          return `<section style="padding:80px 24px;text-align:center;"><span style="background:var(--surface);color:var(--primary);padding:6px 14px;border-radius:999px;font-size:.85rem;font-weight:600;">${esc(b.props.badge)}</span><h1 style="font-size:3rem;margin:18px auto;max-width:780px;line-height:1.1;">${esc(b.props.headline)}</h1><p style="opacity:.8;max-width:620px;margin:0 auto 28px;">${esc(b.props.subheadline)}</p><a href="${esc(b.props.primaryCtaUrl || '#')}" class="btn">${esc(b.props.primaryCtaText)}</a></section>`;
        case 'heading':
          return `<section class="container"><h2>${esc(b.props.text)}</h2></section>`;
        case 'text':
          return `<section class="container"><p>${esc(b.props.text)}</p></section>`;
        case 'image':
          return `<figure class="container"><img src="${esc(b.props.src)}" alt="${esc(b.props.alt)}" style="width:100%;border-radius:var(--radius);" /></figure>`;
        case 'button':
          return `<div class="container" style="text-align:${esc(b.props.align || 'center')};"><a class="btn" href="${esc(b.props.url || '#')}">${esc(b.props.label)}</a></div>`;
        case 'features':
          return `<section class="container"><h2 style="text-align:center;margin-bottom:28px;">${esc(b.props.title)}</h2><div class="grid">${(b.props.items || []).map((i: any) => `<div class="card"><h3>${esc(i.title)}</h3><p>${esc(i.description)}</p></div>`).join('')}</div></section>`;
        case 'pricing':
          return `<section class="container"><h2 style="text-align:center;margin-bottom:28px;">${esc(b.props.title)}</h2><div class="grid">${(b.props.plans || []).map((p: any) => `<div class="card"><h3>${esc(p.name)}</h3><div style="font-size:2rem;font-weight:800;color:var(--primary);margin:10px 0;">${esc(p.price)}</div><p>${esc(p.description)}</p></div>`).join('')}</div></section>`;
        case 'testimonials':
          return `<section class="container"><div class="card" style="text-align:center;"><p style="font-size:1.2rem;font-style:italic;">"${esc(b.props.quote)}"</p><strong style="display:block;margin-top:12px;color:var(--primary);">${esc(b.props.author)}</strong></div></section>`;
        case 'contact-form':
          return `<section class="container" style="max-width:560px;"><div class="card"><h2>${esc(b.props.title)}</h2><form style="display:grid;gap:12px;margin-top:16px;"><input placeholder="Name" style="padding:10px;border-radius:var(--radius);border:1px solid #cbd5e1;" /><input placeholder="Email" style="padding:10px;border-radius:var(--radius);border:1px solid #cbd5e1;" /><button class="btn" type="submit">${esc(b.props.buttonText)}</button></form></div></section>`;
        case 'divider':
          return `<div class="container"><hr style="border:none;border-top:1px solid rgba(15,23,42,.12);" /></div>`;
        case 'footer':
          return `<footer style="padding:32px 24px;text-align:center;opacity:.75;border-top:1px solid rgba(15,23,42,.1);">${esc(b.props.copyright)}</footer>`;
        default:
          return '';
      }
    })
    .join('\n  ');

  return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>${esc(siteName)}</title>
  <style>
    :root { --primary:${theme.primaryColor}; --secondary:${theme.secondaryColor}; --bg:${theme.backgroundColor}; --surface:${theme.surfaceColor}; --text:${theme.textColor}; --radius:${theme.borderRadiusPx}px; }
    * { box-sizing: border-box; margin: 0; padding: 0; }
    body { font-family: ${theme.fontFamily}; background: var(--bg); color: var(--text); line-height: 1.6; }
    .container { max-width: 1100px; margin: 0 auto; padding: 28px 24px; }
    .grid { display: grid; gap: 20px; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); }
    .card { background: var(--surface); border-radius: var(--radius); padding: 24px; border: 1px solid rgba(15,23,42,.08); }
    .btn { display: inline-block; background: var(--primary); color: #fff; padding: 12px 22px; border-radius: var(--radius); text-decoration: none; font-weight: 600; border: none; }
  </style>
</head>
<body>
  ${body}
</body>
</html>`;
}
