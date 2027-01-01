import { queryOptions } from '@tanstack/react-query'
import { getCandidates, getPeople, getProject, getProjects } from '../api/projects.api'
import { projectKeys } from './project.keys'

export const projectsQuery = (orgId: string) => queryOptions({ queryKey: projectKeys.all(orgId), queryFn: ({ signal }) => getProjects(orgId, signal) })
export const projectQuery = (orgId: string, projectId: string) =>
  queryOptions({ queryKey: projectKeys.one(orgId, projectId), queryFn: ({ signal }) => getProject(orgId, projectId, signal) })
export const projectPeopleQuery = (orgId: string, projectId: string) =>
  queryOptions({ queryKey: projectKeys.people(orgId, projectId), queryFn: ({ signal }) => getPeople(orgId, projectId, signal) })
export const candidatesQuery = (orgId: string, projectId: string) =>
  queryOptions({ queryKey: projectKeys.candidates(orgId, projectId), queryFn: ({ signal }) => getCandidates(orgId, projectId, signal), staleTime: 0 })
