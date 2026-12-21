export interface ProjectDetailContent {
  title: string;
  back: string;
  notFound: string;
  members: string;
  supervisor: string;
  review: string;
  empty: string;
  team: string;
  capacity: string;
  code: string;
}
export const projectDetailContent: ProjectDetailContent = {
  title: "Project details",
  back: "All projects",
  notFound: "Project not found in assigned projects.",
  members: "Team members",
  supervisor: "Assigned supervisor",
  review: "Reviewed",
  empty: "No members returned for this team.",
  team: "Team",
  capacity: "Team size",
  code: "Team code",
};
