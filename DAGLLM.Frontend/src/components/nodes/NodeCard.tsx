import { useState, useCallback } from 'react';
import { Handle, Position } from '@xyflow/react';
import type { NodeType, NodeStatus } from '../../types/workflow';
import useWorkflowStore from '../../store/workflowStore';
import './NodeCard.css';

export interface NodeCardData {
  label: string;
  type: NodeType;
  config: Record<string, unknown>;
  status?: NodeStatus;
}

interface NodeCardProps {
  id: string;
  data: NodeCardData;
  selected?: boolean;
  icon: string;
  color: string;
}

export function NodeCard({ id, data, selected, icon, color }: NodeCardProps) {
  const [isEditing, setIsEditing] = useState(false);
  const [configText, setConfigText] = useState(JSON.stringify(data.config || {}, null, 2));
  const updateNode = useWorkflowStore((state) => state.updateNode);

  const status = data.status || 'idle';
  const nodeType = data.type;

  const handleSave = useCallback(() => {
    try {
      const newConfig = JSON.parse(configText);
      updateNode(id, {
        data: { ...data, config: newConfig },
      });
      setIsEditing(false);
    } catch (e) {
      // Invalid JSON, don't save
      alert('Invalid JSON configuration');
    }
  }, [configText, data, id, updateNode]);

  const handleCancel = useCallback(() => {
    setConfigText(JSON.stringify(data.config || {}, null, 2));
    setIsEditing(false);
  }, [data.config]);

  return (
    <div
      className={`node-card type-${nodeType} status-${status} ${selected ? 'selected' : ''}`}
      style={{ borderTopColor: color }}
    >
      <Handle
        type="target"
        position={Position.Top}
        id="top"
        style={{ borderColor: color }}
      />
      <Handle
        type="target"
        position={Position.Left}
        id="left"
        style={{ borderColor: color }}
      />

      <div className="node-card-header">
        <div className="node-card-icon">{icon}</div>
        <div className="node-card-title">{data.label}</div>
        <div className={`node-card-status ${status}`} />
      </div>

      <div className="node-card-body">
        {isEditing ? (
          <div className="node-card-editor">
            <textarea
              value={configText}
              onChange={(e) => setConfigText(e.target.value)}
              rows={6}
              spellCheck={false}
            />
            <div className="node-card-actions">
              <button className="node-card-btn" onClick={handleCancel}>
                Cancel
              </button>
              <button className="node-card-btn" onClick={handleSave}>
                Save
              </button>
            </div>
          </div>
        ) : (
          <>
            <div className="node-card-config">
              <pre>{JSON.stringify(data.config || {}, null, 2)}</pre>
            </div>
            <div className="node-card-actions">
              <button className="node-card-btn" onClick={() => setIsEditing(true)}>
                Edit Config
              </button>
            </div>
          </>
        )}
      </div>

      <Handle
        type="source"
        position={Position.Bottom}
        id="bottom"
        style={{ borderColor: color }}
      />
      <Handle
        type="source"
        position={Position.Right}
        id="right"
        style={{ borderColor: color }}
      />
    </div>
  );
}

export default NodeCard;
