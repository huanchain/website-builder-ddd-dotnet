import React from 'react';
import { useDraggable } from '@dnd-kit/core';
import {
  Navigation,
  Sparkles,
  Heading,
  AlignLeft,
  Image as ImageIcon,
  MousePointerClick,
  LayoutGrid,
  CreditCard,
  Quote,
  Mail,
  Minus,
  PanelBottom,
  Plus
} from 'lucide-react';
import { BLOCK_PALETTE, PaletteItem } from '../../data/blockPalette';
import { BlockType } from '../../types/builder';

const ICON_MAP: Record<BlockType, React.ReactNode> = {
  navbar: <Navigation className="w-4 h-4" />,
  hero: <Sparkles className="w-4 h-4" />,
  heading: <Heading className="w-4 h-4" />,
  text: <AlignLeft className="w-4 h-4" />,
  image: <ImageIcon className="w-4 h-4" />,
  button: <MousePointerClick className="w-4 h-4" />,
  features: <LayoutGrid className="w-4 h-4" />,
  pricing: <CreditCard className="w-4 h-4" />,
  testimonials: <Quote className="w-4 h-4" />,
  'contact-form': <Mail className="w-4 h-4" />,
  divider: <Minus className="w-4 h-4" />,
  footer: <PanelBottom className="w-4 h-4" />
};

const DraggablePaletteCard: React.FC<{ item: PaletteItem; onQuickAdd: (type: BlockType) => void }> = ({
  item,
  onQuickAdd
}) => {
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({
    id: `palette-${item.type}`,
    data: { fromPalette: true, blockType: item.type }
  });

  return (
    <div
      ref={setNodeRef}
      {...listeners}
      {...attributes}
      className={`group flex items-center justify-between gap-2 p-2.5 rounded-xl border bg-slate-900/90 hover:bg-slate-800/90 border-slate-800 hover:border-blue-500/60 cursor-grab active:cursor-grabbing transition select-none ${
        isDragging ? 'opacity-40 ring-2 ring-blue-500' : ''
      }`}
    >
      <div className="flex items-center gap-2.5 min-w-0">
        <div className="w-8 h-8 rounded-lg bg-slate-800 group-hover:bg-blue-600/20 text-blue-400 flex items-center justify-center shrink-0">
          {ICON_MAP[item.type]}
        </div>
        <div className="min-w-0">
          <div className="text-xs font-semibold text-slate-100 truncate">{item.label}</div>
          <div className="text-[11px] text-slate-400 truncate">{item.description}</div>
        </div>
      </div>
      <button
        type="button"
        onPointerDown={(e) => e.stopPropagation()}
        onClick={(e) => {
          e.stopPropagation();
          onQuickAdd(item.type);
        }}
        title="Click to append block"
        className="p-1.5 rounded-lg bg-slate-800 hover:bg-blue-600 text-slate-300 hover:text-white transition shrink-0"
      >
        <Plus className="w-3.5 h-3.5" />
      </button>
    </div>
  );
};

interface ComponentPaletteProps {
  onQuickAdd: (type: BlockType) => void;
}

export const ComponentPalette: React.FC<ComponentPaletteProps> = ({ onQuickAdd }) => {
  const categories = ['Navigation & Hero', 'Content', 'Marketing', 'Structure'] as const;

  return (
    <div className="space-y-5">
      <p className="text-xs text-slate-400 leading-relaxed">
        Drag any block directly onto the canvas, or click <strong className="text-slate-200">+</strong> to insert it.
      </p>
      {categories.map((cat) => (
        <div key={cat}>
          <h4 className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-2">{cat}</h4>
          <div className="space-y-2">
            {BLOCK_PALETTE.filter((item) => item.category === cat).map((item) => (
              <DraggablePaletteCard key={item.type} item={item} onQuickAdd={onQuickAdd} />
            ))}
          </div>
        </div>
      ))}
    </div>
  );
};
