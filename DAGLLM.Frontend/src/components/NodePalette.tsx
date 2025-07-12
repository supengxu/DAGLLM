import { useCallback } from 'react';
import useWorkflowStore from '../store/workflowStore';
import type { NodePaletteItem } from '../types/workflow';
import './NodePalette.css';

const PALETTE_ITEMS: NodePaletteItem[] = [
  {
    type: 'llm',
    name: 'LLM Node',
    description: 'Process with language model',
    icon: '🤖',
    color: '#00f0ff',
    defaultConfig: {
      systemPrompt: 'You are a helpful assistant.',
      maxTokens: 1024,
      temperature: 0.7,
    },
  },
  {
    type: 'skillmatch',
    name: 'Skill Match',
    description: 'Match user intent to skills',
    icon: '🎯',
    color: '#ff006e',
    defaultConfig: {
      skills: [],
      threshold: 0.8,
    },
  },
  {
    type: 'ragsearch',
    name: 'RAG Search',
    description: 'Retrieval augmented generation',
    icon: '📚',
    color: '#8338ec',
    defaultConfig: {
      collection: 'default',
      topK: 5,
    },
  },
  {
    type: 'websearch',
    name: 'Web Search',
    description: 'Search the web',
    icon: '🌐',
    color: '#06ffa5',
    defaultConfig: {
      engine: 'google',
      results: 10,
    },
  },
  {
    type: 'fallback',
    name: 'Fallback',
    description: 'Handle errors gracefully',
    icon: '⚠️',
    color: '#ffb703',
    defaultConfig: {
      message: 'I\'m sorry, I couldn\'t process that request.',
    },
  },
];

export function NodePalette() {
  const isOpen = useWorkflowStore((state) => state.isPaletteOpen);
  const togglePalette = useWorkflowStore((state) => state.togglePalette);

  const handleDragStart = useCallback((e: React.DragEvent, item: NodePaletteItem) => {
    e.dataTransfer.setData('application/json', JSON.stringify(item));
    e.dataTransfer.effectAllowed = 'copy';
    (e.currentTarget as HTMLElement).classList.add('dragging');
  }, []);

  const handleDragEnd = useCallback((e: React.DragEvent) => {
    (e.currentTarget as HTMLElement).classList.remove('dragging');
  }, []);

  return (
    <>
      <div className={`node-palette ${isOpen ? '' : 'collapsed'}`}>
        <div className="node-palette-header">
          <div className="node-palette-title">Node Palette</div>
          <div className="node-palette-subtitle">Drag to add nodes</div>
        </div>

        <div className="node-palette-content">
          <div className="node-palette-section">
            <div className="node-palette-section-title">Processing</div>
            <div className="node-palette-items">
              {PALETTE_ITEMS.map((item) => (
                <div
                  key={item.type}
                  className={`palette-item type-${item.type}`}
                  draggable
                  onDragStart={(e) => handleDragStart(e, item)}
                  onDragEnd={handleDragEnd}
                  title={item.description}
                >
                  <div className="palette-item-icon">{item.icon}</div>
                  <div className="palette-item-info">
                    <div className="palette-item-name">{item.name}</div>
                    <div className="palette-item-description">{item.description}</div>
                  </div>
                </div>
              ))}
            </div>
          </div>

          <div className="node-palette-section">
            <div className="node-palette-section-title">Tips</div>
            <div className="node-palette-footer">
              Connect nodes by dragging from outputs to inputs.
              <br />
              Double-click to edit configuration.
            </div>
          </div>
        </div>
      </div>

      <button
        className="node-palette-toggle"
        onClick={togglePalette}
        aria-label={isOpen ? 'Collapse palette' : 'Expand palette'}
      >
        <span className="node-palette-toggle-icon">
          {isOpen ? '◀' : '▶'}
        </span>
      </button>
    </>
  );
}

export default NodePalette;
