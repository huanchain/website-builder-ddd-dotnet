import React from 'react';
import { Sliders, Plus, Trash2 } from 'lucide-react';
import { BlockNode } from '../../types/builder';

interface PropertyInspectorProps {
  block: BlockNode | null;
  onUpdateProp: (key: string, value: any) => void;
  onUpdateStyle: (key: string, value: string) => void;
}

export const PropertyInspector: React.FC<PropertyInspectorProps> = ({
  block,
  onUpdateProp,
  onUpdateStyle
}) => {
  if (!block) {
    return (
      <div className="h-full flex flex-col items-center justify-center text-center p-6 text-slate-500">
        <Sliders className="w-8 h-8 mb-3 opacity-50" />
        <h4 className="text-sm font-semibold text-slate-300 mb-1">No Block Selected</h4>
        <p className="text-xs leading-relaxed">
          Click any section on the canvas to edit its text, links, cards, colors, and spacing in real time.
        </p>
      </div>
    );
  }

  const field = (label: string, propKey: string, multiline = false) => (
    <div key={propKey}>
      <label className="block text-[11px] font-semibold text-slate-400 mb-1">{label}</label>
      {multiline ? (
        <textarea
          rows={3}
          value={block.props[propKey] ?? ''}
          onChange={(e) => onUpdateProp(propKey, e.target.value)}
          className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-lg text-xs text-white focus:border-blue-500 focus:outline-none"
        />
      ) : (
        <input
          value={block.props[propKey] ?? ''}
          onChange={(e) => onUpdateProp(propKey, e.target.value)}
          className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-lg text-xs text-white focus:border-blue-500 focus:outline-none"
        />
      )}
    </div>
  );

  const renderContentFields = () => {
    switch (block.type) {
      case 'navbar': {
        const links: string[] = Array.isArray(block.props.links) ? block.props.links : [];
        return (
          <>
            {field('Brand Name', 'brand')}
            {field('CTA Button Text', 'ctaText')}
            {field('CTA URL', 'ctaUrl')}
            <div>
              <label className="block text-[11px] font-semibold text-slate-400 mb-1">
                Navigation Links (comma-separated)
              </label>
              <input
                value={links.join(', ')}
                onChange={(e) =>
                  onUpdateProp(
                    'links',
                    e.target.value
                      .split(',')
                      .map((s) => s.trim())
                      .filter(Boolean)
                  )
                }
                className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-lg text-xs text-white"
              />
            </div>
          </>
        );
      }

      case 'hero':
        return (
          <>
            {field('Eyebrow Badge', 'badge')}
            {field('Headline', 'headline', true)}
            {field('Subheadline', 'subheadline', true)}
            {field('Primary CTA Label', 'primaryCtaText')}
            {field('Primary CTA URL', 'primaryCtaUrl')}
            {field('Secondary CTA Label', 'secondaryCtaText')}
          </>
        );

      case 'heading':
        return field('Heading Text', 'text');

      case 'text':
        return field('Paragraph Content', 'text', true);

      case 'image':
        return (
          <>
            {field('Image URL', 'src')}
            {field('Alt Text', 'alt')}
            {field('Caption', 'caption')}
          </>
        );

      case 'button':
        return (
          <>
            {field('Button Label', 'label')}
            {field('Target URL', 'url')}
            <div>
              <label className="block text-[11px] font-semibold text-slate-400 mb-1">Alignment</label>
              <select
                value={block.props.align || 'center'}
                onChange={(e) => onUpdateProp('align', e.target.value)}
                className="w-full px-3 py-2 bg-slate-950 border border-slate-700 rounded-lg text-xs text-white"
              >
                <option value="left">Left</option>
                <option value="center">Center</option>
                <option value="right">Right</option>
              </select>
            </div>
          </>
        );

      case 'features': {
        const items: Array<{ title: string; description: string }> = Array.isArray(block.props.items)
          ? block.props.items
          : [];
        return (
          <>
            {field('Section Title', 'title')}
            <div className="space-y-2.5 pt-2">
              <div className="flex items-center justify-between">
                <span className="text-[11px] font-bold uppercase text-slate-400">Feature Cards</span>
                <button
                  type="button"
                  onClick={() =>
                    onUpdateProp('items', [...items, { title: 'New Feature', description: 'Describe benefit...' }])
                  }
                  className="text-xs text-blue-400 hover:text-blue-300 flex items-center gap-1"
                >
                  <Plus className="w-3 h-3" /> Add
                </button>
              </div>
              {items.map((item, idx) => (
                <div key={idx} className="p-2.5 rounded-lg bg-slate-950 border border-slate-800 space-y-2">
                  <div className="flex justify-between items-center">
                    <span className="text-[10px] font-bold text-slate-500">Card #{idx + 1}</span>
                    <button
                      type="button"
                      onClick={() => onUpdateProp('items', items.filter((_, i) => i !== idx))}
                      className="text-slate-500 hover:text-red-400"
                    >
                      <Trash2 className="w-3 h-3" />
                    </button>
                  </div>
                  <input
                    value={item.title}
                    onChange={(e) => {
                      const next = [...items];
                      next[idx] = { ...item, title: e.target.value };
                      onUpdateProp('items', next);
                    }}
                    className="w-full px-2 py-1.5 bg-slate-900 border border-slate-700 rounded text-xs text-white"
                  />
                  <textarea
                    rows={2}
                    value={item.description}
                    onChange={(e) => {
                      const next = [...items];
                      next[idx] = { ...item, description: e.target.value };
                      onUpdateProp('items', next);
                    }}
                    className="w-full px-2 py-1.5 bg-slate-900 border border-slate-700 rounded text-xs text-white"
                  />
                </div>
              ))}
            </div>
          </>
        );
      }

      case 'pricing': {
        const plans: Array<{ name: string; price: string; description: string }> = Array.isArray(block.props.plans)
          ? block.props.plans
          : [];
        return (
          <>
            {field('Section Title', 'title')}
            <div className="space-y-2.5 pt-2">
              <div className="flex items-center justify-between">
                <span className="text-[11px] font-bold uppercase text-slate-400">Pricing Plans</span>
                <button
                  type="button"
                  onClick={() =>
                    onUpdateProp('plans', [...plans, { name: 'Scale', price: '$49/mo', description: 'For fast-growing teams.' }])
                  }
                  className="text-xs text-blue-400 hover:text-blue-300 flex items-center gap-1"
                >
                  <Plus className="w-3 h-3" /> Add
                </button>
              </div>
              {plans.map((plan, idx) => (
                <div key={idx} className="p-2.5 rounded-lg bg-slate-950 border border-slate-800 space-y-2">
                  <div className="flex gap-2">
                    <input
                      value={plan.name}
                      onChange={(e) => {
                        const next = [...plans];
                        next[idx] = { ...plan, name: e.target.value };
                        onUpdateProp('plans', next);
                      }}
                      className="flex-1 px-2 py-1.5 bg-slate-900 border border-slate-700 rounded text-xs text-white"
                    />
                    <input
                      value={plan.price}
                      onChange={(e) => {
                        const next = [...plans];
                        next[idx] = { ...plan, price: e.target.value };
                        onUpdateProp('plans', next);
                      }}
                      className="w-24 px-2 py-1.5 bg-slate-900 border border-slate-700 rounded text-xs text-white"
                    />
                  </div>
                  <input
                    value={plan.description}
                    onChange={(e) => {
                      const next = [...plans];
                      next[idx] = { ...plan, description: e.target.value };
                      onUpdateProp('plans', next);
                    }}
                    className="w-full px-2 py-1.5 bg-slate-900 border border-slate-700 rounded text-xs text-white"
                  />
                </div>
              ))}
            </div>
          </>
        );
      }

      case 'testimonials':
        return (
          <>
            {field('Section Title', 'title')}
            {field('Customer Quote', 'quote', true)}
            {field('Author Name & Role', 'author')}
          </>
        );

      case 'contact-form':
        return (
          <>
            {field('Form Title', 'title')}
            {field('Submit Button Label', 'buttonText')}
          </>
        );

      case 'footer':
        return field('Copyright Notice', 'copyright');

      default:
        return <p className="text-xs text-slate-400">Use section styling below to customize this block.</p>;
    }
  };

  return (
    <div className="space-y-5">
      <div className="pb-3 border-b border-slate-800">
        <span className="text-[10px] font-bold uppercase tracking-wider px-2 py-0.5 rounded bg-blue-500/20 text-blue-300">
          {block.type}
        </span>
        <div className="text-[11px] font-mono text-slate-500 mt-1">ID: {block.id}</div>
      </div>

      <div className="space-y-3">{renderContentFields()}</div>

      <div className="pt-4 border-t border-slate-800 space-y-3">
        <h4 className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Section Overrides</h4>
        <div className="flex items-center justify-between">
          <label className="text-xs text-slate-300">Custom Background</label>
          <div className="flex items-center gap-1.5">
            <input
              type="color"
              value={block.styles.backgroundColor || '#ffffff'}
              onChange={(e) => onUpdateStyle('backgroundColor', e.target.value)}
              className="w-7 h-7 rounded bg-transparent border border-slate-700 cursor-pointer"
            />
            {block.styles.backgroundColor && (
              <button
                type="button"
                onClick={() => onUpdateStyle('backgroundColor', '')}
                className="text-[10px] text-slate-400 hover:text-white"
              >
                Reset
              </button>
            )}
          </div>
        </div>
        <div className="flex items-center justify-between">
          <label className="text-xs text-slate-300">Custom Text Color</label>
          <div className="flex items-center gap-1.5">
            <input
              type="color"
              value={block.styles.color || '#0f172a'}
              onChange={(e) => onUpdateStyle('color', e.target.value)}
              className="w-7 h-7 rounded bg-transparent border border-slate-700 cursor-pointer"
            />
            {block.styles.color && (
              <button
                type="button"
                onClick={() => onUpdateStyle('color', '')}
                className="text-[10px] text-slate-400 hover:text-white"
              >
                Reset
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
