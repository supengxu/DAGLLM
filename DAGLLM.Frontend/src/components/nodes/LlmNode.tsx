import { memo } from 'react';
import { NodeCard, type NodeCardData } from './NodeCard';

const LLM_ICON = '🤖';
const LLM_COLOR = '#00f0ff';

function LlmNodeComponent(props: { id: string; data: NodeCardData }) {
  return <NodeCard {...props} icon={LLM_ICON} color={LLM_COLOR} />;
}

export const LlmNode = memo(LlmNodeComponent);
export default LlmNode;
