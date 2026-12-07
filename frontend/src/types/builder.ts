export type BlockType =
  | 'navbar'
  | 'hero'
  | 'heading'
  | 'text'
  | 'image'
  | 'button'
  | 'features'
  | 'pricing'
  | 'testimonials'
  | 'contact-form'
  | 'divider'
  | 'footer';

export interface BlockNode {
  id: string;
  type: BlockType;
  props: Record<string, any>;
  styles: Record<string, string>;
  children: BlockNode[];
}

export interface ThemeSettings {
  primaryColor: string;
  secondaryColor: string;
  backgroundColor: string;
  surfaceColor: string;
  textColor: string;
  fontFamily: string;
  borderRadiusPx: number;
}

export interface SeoMetadata {
  metaTitle: string;
  metaDescription: string;
  ogImageUrl?: string | null;
}

export interface PageDto {
  id: string;
  websiteId: string;
  title: string;
  slug: string;
  isHomePage: boolean;
  orderIndex: number;
  seo: SeoMetadata;
  blocks: BlockNode[];
  updatedAtUtc: string;
}

export interface WebsiteSummary {
  id: string;
  name: string;
  subdomain: string;
  description: string;
  status: 'Draft' | 'Published' | 'Archived';
  pageCount: number;
  publishedVersion: number;
  publishedAtUtc?: string | null;
  updatedAtUtc: string;
}

export interface WebsiteDetail {
  id: string;
  ownerId: string;
  name: string;
  subdomain: string;
  description: string;
  status: 'Draft' | 'Published' | 'Archived';
  publishedVersion: number;
  publishedAtUtc?: string | null;
  theme: ThemeSettings;
  pages: PageDto[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface WebsiteTemplate {
  id: string;
  name: string;
  category: string;
  description: string;
  thumbnailUrl: string;
  theme: ThemeSettings;
  defaultBlocks: BlockNode[];
  isFeatured: boolean;
}

export interface UserDto {
  id: string;
  email: string;
  fullName: string;
  role: string;
  createdAtUtc: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserDto;
}

export interface PublishedWebsiteDto {
  websiteId: string;
  name: string;
  subdomain: string;
  description: string;
  version: number;
  publishedAtUtc: string;
  theme: ThemeSettings;
  pages: Array<{
    id: string;
    title: string;
    slug: string;
    isHomePage: boolean;
    orderIndex: number;
    seo: SeoMetadata;
    blocks: BlockNode[];
  }>;
  servedFromCache: boolean;
}

export interface WebsiteSearchHit {
  id: string;
  name: string;
  subdomain: string;
  description: string;
  status: 'Draft' | 'Published' | 'Archived';
  pageTitles: string[];
  publishedVersion: number;
  score: number;
  updatedAtUtc: string;
}

export interface WebsiteSearchResponse {
  query: string;
  totalHits: number;
  page: number;
  pageSize: number;
  engine: string;
  hits: WebsiteSearchHit[];
}

export type ViewportMode = 'desktop' | 'tablet' | 'mobile';
