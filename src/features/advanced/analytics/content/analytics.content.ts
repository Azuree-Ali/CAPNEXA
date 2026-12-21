export interface AnalyticsContent {
  title: string;
  description: string;
  period: string;
  reviews: readonly { title: string; duration: number; route: string }[];
  reviewHeading: string;
  days: string;
  average: string;
  empty: string;
}
export const analyticsContent: AnalyticsContent = {
  title: "Academic analytics",
  description: "Inspect review turnaround for the example cohort.",
  period: "Demonstration cohort",
  reviews: [
    { title: "Atlas design brief · v1", duration: 4, route: "/admin/reviews/atlas-design" },
  ],
  reviewHeading: "Review turnaround",
  days: "days",
  average: "Average review time",
  empty: "No records in this view.",
};
