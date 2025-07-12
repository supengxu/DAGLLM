import { memo } from 'react';
import { NodeCard, type NodeCardData } from './NodeCard';

const RAG_ICON = '📚';
const RAG_COLOR = '#8338ec';

function RagSearchNodeComponent(props: { id: string; data: NodeCardData }) {
  return <NodeCard {...props} icon={RAG_ICON} color={RAG_COLOR} />;
}

export const RagSearchNode = memo(RagSearchNodeComponent);
export default RagSearchNode;
