export interface ProjectDetailContent {
  title: string;
  back: string;
  files: string;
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
  files: "Back to submissions",
  notFound: "Project not found in assigned projects.",
  members: "Team members",
  supervisor: "Assigned supervisor",
  review: "Reviewed",
  empty: "No members returned for this team.",
  team: "Team",
  capacity: "Team size",
  code: "Team code",
};
