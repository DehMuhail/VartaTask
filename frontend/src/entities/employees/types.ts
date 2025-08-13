export type EmployeeReadDTO = {
  id: number;
  firstName: string;
  secondName: string;
  thirdName?: string | null;
  position: string;
  departmentId: number | null;
  departmentName?: string | null;
};

export type EmployeeCreateDTO = {
  firstName: string;
  secondName: string;
  thirdName?: string | null;
  position: string;
  departmentId: number | null;
};
