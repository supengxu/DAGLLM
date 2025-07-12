import { memo } from 'react';
import { NodeCard, type NodeCardData } from './NodeCard';

const WEB_ICON = '🌐';
const WEB_COLOR = '#06ffa5';

function WebSearchNodeComponent(props: { id: string; data: NodeCardData }) {
  return <NodeCard {...props} icon={WEB_ICON} color={WEB_COLOR} />;
}

export const WebSearchNode = memo(WebSearchNodeComponent);
export default WebSearchNode;
