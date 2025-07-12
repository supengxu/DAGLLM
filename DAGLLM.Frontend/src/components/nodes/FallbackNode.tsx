import { memo } from 'react';
import { NodeCard, type NodeCardData } from './NodeCard';

const FALLBACK_ICON = '⚠️';
const FALLBACK_COLOR = '#ffb703';

function FallbackNodeComponent(props: { id: string; data: NodeCardData }) {
  return <NodeCard {...props} icon={FALLBACK_ICON} color={FALLBACK_COLOR} />;
}

export const FallbackNode = memo(FallbackNodeComponent);
export default FallbackNode;
