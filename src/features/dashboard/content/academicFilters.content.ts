import { operationsPreview } from "./operationsPreview.content";

export interface AcademicFilterOptions {
  departments: readonly string[];
  academicYears: readonly string[];
}

export interface AcademicFiltersContent {
  allDepartments: string;
  allAcademicYears: string;
  unavailable: string;
  preview: AcademicFilterOptions;
}

function uniqueValues(values: readonly (string | null)[]): string[] {
  return [...new Set(values.filter((value): value is string => Boolean(value)))].sort();
}

export const academicFiltersContent: AcademicFiltersContent = {
  allDepartments: "All departments",
  allAcademicYears: "All academic years",
  unavailable: "Some academic filters require approved values from the university administrator.",
  preview: {
    departments: uniqueValues([
      ...operationsPreview.students.map(({ department }) => department),
      ...operationsPreview.supervisors.map(({ department }) => department),
    ]),
    academicYears: uniqueValues(
      operationsPreview.students.map(({ academicYear }) => academicYear),
    ).reverse(),
  },
};
