import type { StudentProfileDto } from "@/features/students/types/students.types";
import type { AdminSupervisorDetailDto } from "@/features/supervisors/types/supervisors.types";
import type {
  AdminProposalDetailDto,
  AdminProposalMemberDto,
} from "@/features/proposals/types/proposals.types";
import {
  exampleStudent,
  studentAcademicContext,
} from "@/features/students/content/studentProfile.content";

export interface OperationsPreviewContent {
  students: StudentProfileDto[];
  supervisors: AdminSupervisorDetailDto[];
  proposals: AdminProposalDetailDto[];
  reviewer: string;
  date: string;
}
const date = "2026-11-20T12:00:00Z";
const names = [
  ["Alex", "Morgan"],
  ["Maya", "Chen"],
  ["Nora", "Ibrahim"],
  ["Ethan", "Rivera"],
  ["Lina", "Hassan"],
  ["Sam", "Patel"],
  ["Amira", "Soliman"],
  ["Noah", "Brooks"],
  ["Hana", "Youssef"],
  ["Sara", "Reed"],
  ["Tariq", "Ali"],
  ["Yara", "Nasser"],
  ["Farah", "Adel"],
  ["Ziad", "Shawky"],
  ["Rana", "Nabil"],
  ["Dina", "Younis"],
  ["Rami", "Farouk"],
  ["Salma", "Tarek"],
  ["Omar", "Samir"],
  ["Hadi", "Mahmoud"],
  ["Mai", "Khaled"],
  ["Zain", "Fawzy"],
  ["Nadine", "Sami"],
  ["Kareem", "Waleed"],
  ["Laila", "Hatem"],
  ["Karim", "Badr"],
  ["Noor", "Ashraf"],
  ["Ahmed", "Saber"],
  ["Rita", "George"],
  ["Hassan", "Reda"],
  ["Hala", "Nasr"],
  ["Amr", "Nagi"],
  ["Lara", "Said"],
] as const;
const departments = ["Computer Science", "Information Systems", "Software Engineering"];
const enrolledAt = "2026-09-01T09:00:00Z";
const students: StudentProfileDto[] = names.map(([firstName, lastName], index) => ({
  userId: index ? `${firstName}-${lastName}`.toLowerCase() : exampleStudent.id,
  firstName,
  lastName,
  email: index
    ? `${firstName.toLowerCase()}.${lastName.toLowerCase()}@example.edu`
    : exampleStudent.email,
  studentNumber: index
    ? `ST-${String(index + 1).padStart(3, "0")}`
    : studentAcademicContext.displayId,
  department: departments[index % departments.length],
  academicYear: index % 3 === 1 ? "2026–2027" : exampleStudent.year,
  level: index % 3 === 1 ? "Year 3" : "Year 4",
  isActive: index >= 12 || index % 5 !== 4,
  emailConfirmed: index >= 12 || index % 5 !== 4,
  academicProfileComplete: index >= 12 || index % 5 !== 4,
  createdAt: enrolledAt,
  teams: [],
}));
interface PreviewProject {
  id: number;
  title: string;
  team: string;
  code: string;
  status: "Approved" | "Rejected" | "PendingReview";
  summary: string;
  students: readonly string[];
  supervisorId?: number;
  reviewDate?: string;
}
const projects: readonly PreviewProject[] = [
  {
    id: 1,
    title: "Campus Atlas",
    team: "Atlas",
    code: "ATL",
    status: "Approved",
    summary: "Accessible navigation across university buildings and facilities.",
    students: [exampleStudent.id, "maya-chen"],
    supervisorId: 1,
    reviewDate: date,
  },
  {
    id: 2,
    title: "Library Lens",
    team: "Lens",
    code: "LEN",
    status: "PendingReview",
    summary: "Search and discovery for the university library catalogue.",
    students: ["nora-ibrahim", "ethan-rivera"],
  },
  {
    id: 3,
    title: "Campus Maps",
    team: "Maps",
    code: "MAP",
    status: "Approved",
    summary: "A directory of campus services and accessible routes.",
    students: ["lina-hassan", "sam-patel"],
    reviewDate: date,
  },
  {
    id: 4,
    title: "Lab Inventory",
    team: "Inventory",
    code: "INV",
    status: "Rejected",
    summary: "Inventory tracking for shared technical laboratories.",
    students: ["amira-soliman", "noah-brooks"],
    reviewDate: date,
  },
  {
    id: 5,
    title: "Research Archive",
    team: "Archive",
    code: "ARC",
    status: "PendingReview",
    summary: "A structured archive for student research outputs.",
    students: ["hana-youssef", "sara-reed"],
  },
  {
    id: 6,
    title: "Studio Scheduler",
    team: "Studio",
    code: "STD",
    status: "Approved",
    summary: "Scheduling for shared studio rooms and equipment.",
    students: ["tariq-ali", "yara-nasser"],
    reviewDate: date,
  },
  {
    id: 7,
    title: "Transit Demand Forecast",
    team: "Wayline",
    code: "WAY",
    status: "Approved",
    summary:
      "Forecast shuttle demand from boarding counts to help dispatchers plan extra trips between lectures.",
    students: ["farah-adel", "ziad-shawky", "rana-nabil"],
    supervisorId: 6,
    reviewDate: "2026-11-18T09:00:00Z",
  },
  {
    id: 8,
    title: "Arabic Manuscript Search",
    team: "Diwan",
    code: "DWN",
    status: "Approved",
    summary:
      "Index digitized manuscripts by author, subject and alternative spellings of Arabic titles.",
    students: ["dina-younis", "rami-farouk"],
    supervisorId: 2,
    reviewDate: "2026-11-16T10:00:00Z",
  },
  {
    id: 9,
    title: "Solar Energy Monitor",
    team: "Helio",
    code: "HEL",
    status: "Approved",
    summary: "Compare rooftop panel readings with building demand and flag gaps in meter data.",
    students: ["salma-tarek", "omar-samir"],
    supervisorId: 3,
    reviewDate: "2026-11-13T12:00:00Z",
  },
  {
    id: 10,
    title: "Lecture Search",
    team: "Echo",
    code: "ECH",
    status: "Approved",
    summary:
      "Connect keyword matches in lecture transcripts to the corresponding recording timestamps.",
    students: ["hadi-mahmoud", "mai-khaled", "zain-fawzy"],
    supervisorId: 2,
    reviewDate: "2026-11-11T13:00:00Z",
  },
  {
    id: 11,
    title: "Water Quality Observatory",
    team: "Delta",
    code: "DLT",
    status: "Approved",
    summary:
      "Combine readings from river sampling stations into a searchable history of water quality.",
    students: ["nadine-sami", "kareem-waleed"],
    supervisorId: 3,
    reviewDate: "2026-11-09T11:00:00Z",
  },
  {
    id: 12,
    title: "Crop Disease Recognition",
    team: "Orchard",
    code: "ORC",
    status: "Approved",
    summary:
      "Classify leaf images and route uncertain predictions to agricultural researchers for review.",
    students: ["laila-hatem", "karim-badr"],
    supervisorId: 6,
    reviewDate: "2026-11-06T08:00:00Z",
  },
  {
    id: 13,
    title: "Open Data Catalogue",
    team: "Index",
    code: "IDX",
    status: "Approved",
    summary:
      "Help researchers discover public datasets by topic, geography, licence and file format.",
    students: ["noor-ashraf", "ahmed-saber", "rita-george"],
    supervisorId: 2,
    reviewDate: "2026-11-04T10:00:00Z",
  },
  {
    id: 14,
    title: "Workshop Seat Planner",
    team: "Mosaic",
    code: "MSC",
    status: "Approved",
    summary:
      "Reconcile registration lists with room capacity and generate waiting lists for training sessions.",
    students: ["hassan-reda", "hala-nasr"],
    supervisorId: 3,
    reviewDate: "2026-11-02T10:30:00Z",
  },
  {
    id: 15,
    title: "Food Rescue Network",
    team: "Harvest",
    code: "HRV",
    status: "Approved",
    summary:
      "Coordinate surplus food pickups between university cafeterias and nearby community kitchens.",
    students: ["amr-nagi", "lara-said"],
    supervisorId: 3,
    reviewDate: "2026-10-29T12:00:00Z",
  },
];
const reviewer = "Jordan Blake";
const studentById = new Map(students.map((student) => [student.userId, student]));
const submitted = "2026-10-24T12:00:00Z";
const proposals = projects.map(
  ({
    id: projectId,
    title,
    team: name,
    code: teamCode,
    status,
    summary,
    students: ids,
    reviewDate,
  }): AdminProposalDetailDto => {
    const members = ids
      .map((id) => {
        const student = studentById.get(id);
        if (!student) throw new Error("Unknown preview student " + id);
        return student;
      })
      .map((student, position): AdminProposalMemberDto => {
        student.teams.push({
          teamId: projectId,
          name,
          teamCode,
          isLeader: position === 0,
          isCreator: position === 0,
          joinedAt: enrolledAt,
          projects: [{ projectId, title, status, createdAt: submitted }],
        });
        return {
          userId: student.userId,
          firstName: student.firstName,
          lastName: student.lastName,
          email: student.email,
          studentNumber: student.studentNumber ?? "",
          department: student.department,
          academicYear: student.academicYear,
          isLeader: position === 0,
          joinedAt: enrolledAt,
        };
      });
    return {
      projectId,
      title,
      status,
      createdAt: submitted,
      submittedAt: submitted,
      description: summary,
      team: {
        teamId: projectId,
        name,
        teamCode,
        maxMembers: 5,
        memberCount: members.length,
        members,
      },
      review:
        status === "PendingReview"
          ? null
          : {
              decision: status,
              reason:
                status === "Rejected" ? "The submission requires a feasible delivery plan." : null,
              reviewedByUserId: null,
              reviewedByName: reviewer,
              reviewedAt: reviewDate ?? null,
            },
    };
  },
);
export const operationsPreview: OperationsPreviewContent = {
  students,
  proposals,
  reviewer,
  date,
  supervisors: (
    [
      ["Olivia", "Bennett", "Distributed systems", 3, true],
      ["Daniel", "Reed", "Information retrieval", 4, true],
      ["Leila", "Mansour", "Data engineering", 4, true],
      ["Omar", "Kamal", "Human-computer interaction", 0, true],
      ["Priya", "Shah", "Software testing", 3, false],
      ["Adam", "Salem", "Applied machine learning", 2, true],
    ] as const
  ).map(([firstName, lastName, specialization, maxProjects, isActive], index) => {
    const assignedProjects = projects
      .filter((p) => p.status === "Approved" && p.supervisorId === index + 1)
      .map((p) => ({
        projectId: p.id,
        title: p.title,
        status: p.status,
        teamId: p.id,
        teamName: p.team,
        teamCode: p.code,
      }));
    return {
      supervisorId: index + 1,
      userId: `faculty-${index + 1}`,
      firstName,
      lastName,
      specialization,
      maxProjects,
      isActive,
      email: `${String(firstName).toLowerCase()}.faculty@example.edu`,
      department: departments[index % departments.length],
      researchInterests: specialization,
      assignedProjects,
      assignedProjectsCount: assignedProjects.length,
      availableCapacity: maxProjects - assignedProjects.length,
    };
  }),
};
