import React from 'react';
import { ThemeSettings } from '../../types/builder';

interface ThemePanelProps {
  theme: ThemeSettings;
  onChange: (theme: ThemeSettings) => void;
}

const PRESETS: Array<{ name: string; theme: ThemeSettings }> = [
  {
    name: 'Ocean SaaS',
    theme: {
      primaryColor: '#2563eb',
      secondaryColor: '#7c3aed',
      backgroundColor: '#ffffff',
      surfaceColor: '#f8fafc',
      textColor: '#0f172a',
      fontFamily: 'Inter, system-ui, sans-serif',
      borderRadiusPx: 12
    }
  },
  {
    name: 'Midnight Neon',
    theme: {
      primaryColor: '#8b5cf6',
      secondaryColor: '#ec4899',
      backgroundColor: '#0f172a',
      surfaceColor: '#1e293b',
      textColor: '#f8fafc',
      fontFamily: 'Inter, system-ui, sans-serif',
      borderRadiusPx: 16
    }
  },
  {
    name: 'Warm Espresso',
    theme: {
      primaryColor: '#b45309',
      secondaryColor: '#0f766e',
      backgroundColor: '#fffbeb',
      surfaceColor: '#fef3c7',
      textColor: '#1c1917',
      fontFamily: 'Georgia, serif',
      borderRadiusPx: 8
    }
  },
  {
    name: 'Emerald Mint',
    theme: {
      primaryColor: '#059669',
      secondaryColor: '#0284c7',
      backgroundColor: '#f8fafc',
      surfaceColor: '#ecfdf5',
      textColor: '#064e3b',
      fontFamily: 'Inter, system-ui, sans-serif',
      borderRadiusPx: 14
    }
  }
];

export const ThemePanel: React.FC<ThemePanelProps> = ({ theme, onChange }) => {
  const update = (key: keyof ThemeSettings, value: string | number) => {
    onChange({ ...theme, [key]: value });
  };

  return (
    <div className="space-y-5">
      <div>
        <h4 className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-2">Quick Presets</h4>
        <div className="grid grid-cols-2 gap-2">
          {PRESETS.map((preset) => (
            <button
              key={preset.name}
              type="button"
              onClick={() => onChange(preset.theme)}
              className="p-2 rounded-xl border border-slate-800 hover:border-blue-500 bg-slate-900 text-left transition"
            >
              <div className="flex gap-1 mb-1.5">
                <span className="w-4 h-4 rounded-full" style={{ background: preset.theme.primaryColor }} />
                <span className="w-4 h-4 rounded-full" style={{ background: preset.theme.backgroundColor }} />
                <span className="w-4 h-4 rounded-full" style={{ background: preset.theme.textColor }} />
              </div>
              <span className="text-[11px] font-semibold text-slate-200">{preset.name}</span>
            </button>
          ))}
        </div>
      </div>

      <div className="space-y-3 pt-3 border-t border-slate-800">
        <h4 className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Palette Colors</h4>
        {(
          [
            ['primaryColor', 'Primary Accent'],
            ['secondaryColor', 'Secondary Accent'],
            ['backgroundColor', 'Page Background'],
            ['surfaceColor', 'Card Surface'],
            ['textColor', 'Body Text']
          ] as Array<[keyof ThemeSettings, string]>
        ).map(([field, label]) => (
          <div key={field} className="flex items-center justify-between gap-2">
            <label className="text-xs text-slate-300">{label}</label>
            <div className="flex items-center gap-2">
              <input
                type="color"
                value={String(theme[field])}
                onChange={(e) => update(field, e.target.value)}
                className="w-7 h-7 rounded border border-slate-700 bg-transparent cursor-pointer"
              />
              <span className="text-[11px] font-mono text-slate-400 w-16">{String(theme[field])}</span>
            </div>
          </div>
        ))}
      </div>

      <div className="space-y-3 pt-3 border-t border-slate-800">
        <div>
          <label className="block text-xs text-slate-300 mb-1">Typography</label>
          <select
            value={theme.fontFamily}
            onChange={(e) => update('fontFamily', e.target.value)}
            className="w-full px-2.5 py-2 bg-slate-950 border border-slate-700 rounded-lg text-xs text-white"
          >
            <option value="Inter, system-ui, sans-serif">Inter (Modern Sans)</option>
            <option value="Georgia, serif">Georgia (Editorial Serif)</option>
            <option value="'SF Mono', ui-monospace, monospace">Monospace (Developer)</option>
          </select>
        </div>

        <div>
          <div className="flex justify-between text-xs text-slate-300 mb-1">
            <span>Border Radius</span>
            <span className="font-mono text-slate-400">{theme.borderRadiusPx}px</span>
          </div>
          <input
            type="range"
            min={0}
            max={28}
            value={theme.borderRadiusPx}
            onChange={(e) => update('borderRadiusPx', Number(e.target.value))}
            className="w-full accent-blue-500"
          />
        </div>
      </div>
    </div>
  );
};
