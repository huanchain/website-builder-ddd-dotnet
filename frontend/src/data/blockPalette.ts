import { BlockNode, BlockType, ThemeSettings, WebsiteTemplate } from '../types/builder';

export interface PaletteItem {
  type: BlockType;
  label: string;
  category: 'Navigation & Hero' | 'Content' | 'Marketing' | 'Structure';
  description: string;
  defaultProps: Record<string, any>;
  defaultStyles?: Record<string, string>;
}

export const BLOCK_PALETTE: PaletteItem[] = [
  {
    type: 'navbar',
    label: 'Navigation Bar',
    category: 'Navigation & Hero',
    description: 'Brand logo, links, and primary CTA button',
    defaultProps: {
      brand: 'SiteForge',
      links: ['Features', 'Pricing', 'Contact'],
      ctaText: 'Get Started',
      ctaUrl: '#contact'
    }
  },
  {
    type: 'hero',
    label: 'Hero Section',
    category: 'Navigation & Hero',
    description: 'Bold headline, subtitle, badge, and dual CTAs',
    defaultProps: {
      badge: 'Launch Faster',
      headline: 'Design & ship websites with drag-and-drop ease',
      subheadline: 'Build responsive landing pages powered by a clean .NET 8 DDD backend, SQL Server, and Redis edge caching.',
      primaryCtaText: 'Start Building',
      primaryCtaUrl: '#pricing',
      secondaryCtaText: 'Explore Features'
    }
  },
  {
    type: 'heading',
    label: 'Section Heading',
    category: 'Content',
    description: 'Large structured section headline',
    defaultProps: { text: 'Crafted for modern teams' }
  },
  {
    type: 'text',
    label: 'Rich Paragraph',
    category: 'Content',
    description: 'Editorial paragraph copy block',
    defaultProps: {
      text: 'Customize every block in real time. Adjust colors, typography, spacing, and publish directly to your live subdomain.'
    }
  },
  {
    type: 'image',
    label: 'Media Image',
    category: 'Content',
    description: 'Responsive showcase image with caption',
    defaultProps: {
      src: 'https://images.unsplash.com/photo-1498050108023-c5249f4df085?w=1200',
      alt: 'Product workspace',
      caption: 'Visual editing meets clean semantic HTML'
    }
  },
  {
    type: 'button',
    label: 'CTA Button',
    category: 'Content',
    description: 'Standalone aligned call-to-action button',
    defaultProps: {
      label: 'Launch Now',
      url: '#contact',
      align: 'center'
    }
  },
  {
    type: 'features',
    label: 'Features Grid',
    category: 'Marketing',
    description: '3-column responsive feature highlights',
    defaultProps: {
      title: 'Why teams love SiteForge',
      items: [
        { title: 'Drag & Drop Canvas', description: 'Reorder and compose responsive blocks effortlessly.' },
        { title: 'Redis Edge Cache', description: 'Instant snapshot delivery for published websites.' },
        { title: 'HTML5 Export', description: 'Export clean standalone HTML and CSS anytime.' }
      ]
    }
  },
  {
    type: 'pricing',
    label: 'Pricing Tiers',
    category: 'Marketing',
    description: 'Flexible pricing cards with CTA buttons',
    defaultProps: {
      title: 'Simple, transparent pricing',
      plans: [
        { name: 'Starter', price: '$0/mo', description: 'Great for personal projects and prototypes.' },
        { name: 'Pro', price: '$29/mo', description: 'Unlimited pages, custom themes, and Redis caching.' },
        { name: 'Enterprise', price: '$99/mo', description: 'Dedicated cluster, RBAC, and SLA support.' }
      ]
    }
  },
  {
    type: 'testimonials',
    label: 'Testimonial Quote',
    category: 'Marketing',
    description: 'Social proof quote card with author',
    defaultProps: {
      title: 'Loved by builders',
      quote: 'We redesigned our entire product launch site in 15 minutes with zero frontend bottlenecks.',
      author: 'Huan Tran, Principal Architect'
    }
  },
  {
    type: 'contact-form',
    label: 'Contact Form',
    category: 'Marketing',
    description: 'Lead-capture form with name, email, and message',
    defaultProps: {
      title: 'Get in touch',
      buttonText: 'Send Message'
    }
  },
  {
    type: 'divider',
    label: 'Section Divider',
    category: 'Structure',
    description: 'Subtle horizontal rule separating sections',
    defaultProps: {}
  },
  {
    type: 'footer',
    label: 'Footer',
    category: 'Structure',
    description: 'Clean copyright footer bar',
    defaultProps: {
      copyright: '© 2026 Built with SiteForge Website Builder.'
    }
  }
];

export function createBlockInstance(type: BlockType): BlockNode {
  const def = BLOCK_PALETTE.find((p) => p.type === type) ?? BLOCK_PALETTE[0];
  return {
    id: `${type}-${Math.random().toString(36).slice(2, 10)}`,
    type: def.type,
    props: JSON.parse(JSON.stringify(def.defaultProps)),
    styles: { ...(def.defaultStyles ?? {}) },
    children: []
  };
}

export const DEFAULT_THEME: ThemeSettings = {
  primaryColor: '#2563eb',
  secondaryColor: '#7c3aed',
  backgroundColor: '#ffffff',
  surfaceColor: '#f8fafc',
  textColor: '#0f172a',
  fontFamily: 'Inter, system-ui, sans-serif',
  borderRadiusPx: 12
};

export const FALLBACK_TEMPLATES: WebsiteTemplate[] = [
  {
    id: '11111111-1111-4111-8111-111111111101',
    name: 'SaaS Launchpad',
    category: 'SaaS',
    description: 'High-converting SaaS landing page with navbar, hero, feature grid, pricing, and contact form.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1460925895917-afdab827c52f?w=800',
    theme: DEFAULT_THEME,
    isFeatured: true,
    defaultBlocks: [
      createBlockInstance('navbar'),
      createBlockInstance('hero'),
      createBlockInstance('features'),
      createBlockInstance('pricing'),
      createBlockInstance('testimonials'),
      createBlockInstance('contact-form'),
      createBlockInstance('footer')
    ]
  },
  {
    id: '11111111-1111-4111-8111-111111111102',
    name: 'Dark Creative Studio',
    category: 'Portfolio',
    description: 'Bold dark-mode agency portfolio with showcase imagery and contact section.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1507238691740-187a5b1d37b8?w=800',
    theme: {
      primaryColor: '#8b5cf6',
      secondaryColor: '#ec4899',
      backgroundColor: '#0f172a',
      surfaceColor: '#1e293b',
      textColor: '#f8fafc',
      fontFamily: 'Inter, system-ui, sans-serif',
      borderRadiusPx: 16
    },
    isFeatured: true,
    defaultBlocks: [
      createBlockInstance('navbar'),
      createBlockInstance('hero'),
      createBlockInstance('image'),
      createBlockInstance('features'),
      createBlockInstance('contact-form'),
      createBlockInstance('footer')
    ]
  }
];
