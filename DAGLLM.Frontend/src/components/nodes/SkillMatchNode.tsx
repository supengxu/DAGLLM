import { memo } from 'react';
import { NodeCard, type NodeCardData } from './NodeCard';

const SKILL_ICON = '🎯';
const SKILL_COLOR = '#ff006e';

function SkillMatchNodeComponent(props: { id: string; data: NodeCardData }) {
  return <NodeCard {...props} icon={SKILL_ICON} color={SKILL_COLOR} />;
}

export const SkillMatchNode = memo(SkillMatchNodeComponent);
export default SkillMatchNode;
