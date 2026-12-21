import { connected, isObject } from "@/lib/api/api-client";
import {
  academicFiltersContent,
  type AcademicFilterOptions,
} from "../content/academicFilters.content";

function configuredValues(values: unknown): string[] {
  if (!Array.isArray(values)) return [];
  return [
    ...new Set(
      values.filter(
        (value: unknown): value is string =>
          typeof value === "string" && value.length > 0 && value === value.trim(),
      ),
    ),
  ];
}

function approvedOptions(raw: string | undefined): AcademicFilterOptions {
  if (raw) {
    try {
      const value: unknown = JSON.parse(raw);
      if (isObject(value)) {
        return {
          departments: configuredValues(value.departments),
          academicYears: configuredValues(value.academicYears),
        };
      }
    } catch {
      // Treat malformed deployment configuration as unavailable.
    }
  }
  return { departments: [], academicYears: [] };
}

export const academicFilterOptions = connected
  ? approvedOptions(import.meta.env.VITE_ADMIN_ACADEMIC_FILTERS)
  : academicFiltersContent.preview;
