import React from 'react';
import { BlockNode, ThemeSettings } from '../../types/builder';

interface BlockRendererProps {
  block: BlockNode;
  theme: ThemeSettings;
}

export const BlockRenderer: React.FC<BlockRendererProps> = ({ block, theme }) => {
  const customStyle: React.CSSProperties = {
    backgroundColor: block.styles.backgroundColor || undefined,
    color: block.styles.color || undefined,
    paddingTop: block.styles.paddingTop || undefined,
    paddingBottom: block.styles.paddingBottom || undefined,
    textAlign: (block.styles.textAlign as any) || undefined
  };

  const radius = `${theme.borderRadiusPx}px`;

  switch (block.type) {
    case 'navbar': {
      const links: string[] = Array.isArray(block.props.links) ? block.props.links : ['Features', 'Pricing', 'Contact'];
      return (
        <header
          style={{ borderBottom: '1px solid rgba(15,23,42,0.1)', ...customStyle }}
          className="px-6 py-4 flex flex-wrap items-center justify-between gap-4"
        >
          <span className="font-extrabold text-lg tracking-tight" style={{ color: theme.primaryColor }}>
            {block.props.brand || 'SiteForge'}
          </span>
          <nav className="flex items-center gap-6 text-sm font-medium opacity-80">
            {links.map((link, i) => (
              <span key={i} className="cursor-default hover:opacity-100">
                {link}
              </span>
            ))}
          </nav>
          <span
            style={{ backgroundColor: theme.primaryColor, color: '#ffffff', borderRadius: radius }}
            className="px-4 py-2 text-sm font-semibold shadow-sm"
          >
            {block.props.ctaText || 'Get Started'}
          </span>
        </header>
      );
    }

    case 'hero':
      return (
        <section style={customStyle} className="px-6 py-16 text-center">
          <div className="max-w-3xl mx-auto">
            {block.props.badge && (
              <span
                style={{ backgroundColor: theme.surfaceColor, color: theme.primaryColor }}
                className="inline-block px-3.5 py-1 rounded-full text-xs font-semibold mb-4 border border-black/5"
              >
                {block.props.badge}
              </span>
            )}
            <h1 className="text-4xl md:text-5xl font-extrabold leading-tight tracking-tight mb-4">
              {block.props.headline || 'Build websites visually'}
            </h1>
            <p className="text-lg opacity-80 max-w-2xl mx-auto mb-8">
              {block.props.subheadline || 'Drag, drop, customize, and publish in minutes.'}
            </p>
            <div className="flex flex-wrap items-center justify-center gap-3">
              <span
                style={{ backgroundColor: theme.primaryColor, color: '#fff', borderRadius: radius }}
                className="px-6 py-3 font-semibold text-sm shadow"
              >
                {block.props.primaryCtaText || 'Start Building'}
              </span>
              {block.props.secondaryCtaText && (
                <span
                  style={{ border: `2px solid ${theme.primaryColor}`, color: theme.primaryColor, borderRadius: radius }}
                  className="px-6 py-2.5 font-semibold text-sm"
                >
                  {block.props.secondaryCtaText}
                </span>
              )}
            </div>
          </div>
        </section>
      );

    case 'heading':
      return (
        <section style={customStyle} className="px-6 pt-8 pb-2 max-w-5xl mx-auto">
          <h2 className="text-3xl font-bold tracking-tight">{block.props.text || 'Section Heading'}</h2>
        </section>
      );

    case 'text':
      return (
        <section style={customStyle} className="px-6 py-3 max-w-5xl mx-auto">
          <p className="text-base leading-relaxed opacity-85">{block.props.text || 'Paragraph text...'}</p>
        </section>
      );

    case 'image':
      return (
        <figure style={customStyle} className="px-6 py-6 max-w-5xl mx-auto">
          <img
            src={block.props.src || 'https://images.unsplash.com/photo-1498050108023-c5249f4df085?w=1200'}
            alt={block.props.alt || 'Image'}
            style={{ borderRadius: radius }}
            className="w-full max-h-[420px] object-cover shadow-md"
          />
          {block.props.caption && (
            <figcaption className="text-xs opacity-70 mt-2 text-center">{block.props.caption}</figcaption>
          )}
        </figure>
      );

    case 'button':
      return (
        <div
          style={{ textAlign: block.props.align || 'center', ...customStyle }}
          className="px-6 py-5 max-w-5xl mx-auto"
        >
          <span
            style={{ backgroundColor: theme.primaryColor, color: '#ffffff', borderRadius: radius }}
            className="inline-block px-6 py-3 font-semibold text-sm shadow"
          >
            {block.props.label || 'Click Me'}
          </span>
        </div>
      );

    case 'features': {
      const items: Array<{ title: string; description: string }> = Array.isArray(block.props.items)
        ? block.props.items
        : [];
      return (
        <section style={customStyle} className="px-6 py-14 max-w-6xl mx-auto">
          <h2 className="text-2xl md:text-3xl font-bold text-center mb-10">
            {block.props.title || 'Features'}
          </h2>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
            {items.map((item, idx) => (
              <div
                key={idx}
                style={{ backgroundColor: theme.surfaceColor, borderRadius: radius }}
                className="p-6 border border-black/10"
              >
                <div
                  style={{ backgroundColor: theme.primaryColor }}
                  className="w-9 h-9 rounded-lg mb-4 opacity-90 flex items-center justify-center text-white font-bold text-sm"
                >
                  {idx + 1}
                </div>
                <h3 className="font-bold text-lg mb-2">{item.title}</h3>
                <p className="text-sm opacity-80 leading-relaxed">{item.description}</p>
              </div>
            ))}
          </div>
        </section>
      );
    }

    case 'pricing': {
      const plans: Array<{ name: string; price: string; description: string }> = Array.isArray(block.props.plans)
        ? block.props.plans
        : [];
      return (
        <section style={customStyle} className="px-6 py-14 max-w-6xl mx-auto">
          <h2 className="text-2xl md:text-3xl font-bold text-center mb-10">
            {block.props.title || 'Pricing'}
          </h2>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
            {plans.map((plan, idx) => (
              <div
                key={idx}
                style={{ backgroundColor: theme.surfaceColor, borderRadius: radius }}
                className="p-6 border border-black/10 flex flex-col justify-between"
              >
                <div>
                  <h3 className="font-bold text-lg mb-2">{plan.name}</h3>
                  <div className="text-3xl font-extrabold mb-3" style={{ color: theme.primaryColor }}>
                    {plan.price}
                  </div>
                  <p className="text-sm opacity-80 mb-6">{plan.description}</p>
                </div>
                <span
                  style={{ backgroundColor: theme.primaryColor, color: '#fff', borderRadius: radius }}
                  className="block text-center py-2.5 text-sm font-semibold"
                >
                  Choose {plan.name}
                </span>
              </div>
            ))}
          </div>
        </section>
      );
    }

    case 'testimonials':
      return (
        <section style={customStyle} className="px-6 py-14 max-w-4xl mx-auto">
          <h2 className="text-2xl font-bold text-center mb-8">{block.props.title || 'Testimonials'}</h2>
          <blockquote
            style={{ backgroundColor: theme.surfaceColor, borderRadius: radius }}
            className="p-8 border border-black/10 text-center"
          >
            <p className="text-lg italic mb-4">“{block.props.quote}”</p>
            <footer className="font-semibold text-sm" style={{ color: theme.primaryColor }}>
              — {block.props.author}
            </footer>
          </blockquote>
        </section>
      );

    case 'contact-form':
      return (
        <section style={customStyle} className="px-6 py-14 max-w-xl mx-auto">
          <div
            style={{ backgroundColor: theme.surfaceColor, borderRadius: radius }}
            className="p-8 border border-black/10"
          >
            <h2 className="text-2xl font-bold mb-5">{block.props.title || 'Get in touch'}</h2>
            <div className="space-y-3 pointer-events-none">
              <input
                readOnly
                placeholder="Your name"
                style={{ borderRadius: radius }}
                className="w-full px-3.5 py-2.5 bg-white/80 text-slate-900 border border-slate-300 text-sm"
              />
              <input
                readOnly
                placeholder="you@example.com"
                style={{ borderRadius: radius }}
                className="w-full px-3.5 py-2.5 bg-white/80 text-slate-900 border border-slate-300 text-sm"
              />
              <textarea
                readOnly
                rows={3}
                placeholder="Tell us about your project..."
                style={{ borderRadius: radius }}
                className="w-full px-3.5 py-2.5 bg-white/80 text-slate-900 border border-slate-300 text-sm"
              />
              <span
                style={{ backgroundColor: theme.primaryColor, color: '#fff', borderRadius: radius }}
                className="inline-block px-5 py-2.5 text-sm font-semibold"
              >
                {block.props.buttonText || 'Send Message'}
              </span>
            </div>
          </div>
        </section>
      );

    case 'divider':
      return (
        <div style={customStyle} className="px-6 py-5 max-w-5xl mx-auto">
          <hr className="border-t border-black/15" />
        </div>
      );

    case 'footer':
      return (
        <footer
          style={{ borderTop: '1px solid rgba(15,23,42,0.1)', ...customStyle }}
          className="px-6 py-8 text-center text-sm opacity-75"
        >
          {block.props.copyright || '© 2026 SiteForge'}
        </footer>
      );

    default:
      return null;
  }
};
