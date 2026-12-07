import React, { useState } from 'react';
import { X, Copy, Check, Download, Code2, Eye } from 'lucide-react';

interface PreviewModalProps {
  siteName: string;
  html: string;
  onClose: () => void;
}

export const PreviewModal: React.FC<PreviewModalProps> = ({ siteName, html, onClose }) => {
  const [tab, setTab] = useState<'preview' | 'code'>('preview');
  const [copied, setCopied] = useState(false);

  const handleCopy = async () => {
    await navigator.clipboard.writeText(html);
    setCopied(true);
    setTimeout(() => setCopied(false), 1800);
  };

  const handleDownload = () => {
    const blob = new Blob([html], { type: 'text/html;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `${siteName.toLowerCase().replace(/[^a-z0-9]+/g, '-') || 'website'}.html`;
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="fixed inset-0 bg-black/80 backdrop-blur-sm z-50 flex items-center justify-center p-4">
      <div className="bg-slate-900 border border-slate-800 rounded-2xl w-full max-w-6xl h-[88vh] flex flex-col overflow-hidden shadow-2xl">
        <div className="px-5 py-3.5 border-b border-slate-800 flex items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <h3 className="font-bold text-white text-sm">{siteName} — Export &amp; Live Preview</h3>
            <div className="flex bg-slate-950 p-1 rounded-lg border border-slate-800">
              <button
                onClick={() => setTab('preview')}
                className={`px-3 py-1 text-xs font-medium rounded-md flex items-center gap-1.5 ${
                  tab === 'preview' ? 'bg-blue-600 text-white' : 'text-slate-400'
                }`}
              >
                <Eye className="w-3.5 h-3.5" /> Live Render
              </button>
              <button
                onClick={() => setTab('code')}
                className={`px-3 py-1 text-xs font-medium rounded-md flex items-center gap-1.5 ${
                  tab === 'code' ? 'bg-blue-600 text-white' : 'text-slate-400'
                }`}
              >
                <Code2 className="w-3.5 h-3.5" /> HTML5 Code
              </button>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <button
              onClick={handleCopy}
              className="px-3 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-xs font-medium text-white flex items-center gap-1.5"
            >
              {copied ? <Check className="w-3.5 h-3.5 text-emerald-400" /> : <Copy className="w-3.5 h-3.5" />}
              {copied ? 'Copied!' : 'Copy HTML'}
            </button>
            <button
              onClick={handleDownload}
              className="px-3 py-1.5 rounded-lg bg-blue-600 hover:bg-blue-500 text-xs font-semibold text-white flex items-center gap-1.5"
            >
              <Download className="w-3.5 h-3.5" /> Download .html
            </button>
            <button onClick={onClose} className="p-1.5 rounded-lg bg-slate-800 text-slate-300 hover:text-white">
              <X className="w-4 h-4" />
            </button>
          </div>
        </div>

        <div className="flex-1 bg-white overflow-hidden">
          {tab === 'preview' ? (
            <iframe title="Website Preview" srcDoc={html} className="w-full h-full border-0" />
          ) : (
            <pre className="w-full h-full overflow-auto bg-slate-950 text-emerald-300 p-5 text-xs font-mono leading-relaxed">
              {html}
            </pre>
          )}
        </div>
      </div>
    </div>
  );
};
