# sforge-script: GitVersion.cmake 1.2.0
# Shipped by sforge (skills/git-version). Copy it into the project unchanged, next to
# Update-GitVersion.ps1, so that every build works without sforge.
#
# Writes the version from the git tags into generated files at CMake configure time, and
# makes CMake configure again when HEAD, the branch, the index, or the tags change, so the
# next build carries the new version. Include it in the top-level CMakeLists.txt, before
# project():
#
#   cmake_minimum_required(VERSION 3.22)
#   include(${CMAKE_CURRENT_LIST_DIR}/tools/GitVersion.cmake)
#   git_version(OUTPUT version.txt main/version.h)
#   include($ENV{IDF_PATH}/tools/cmake/project.cmake)
#   project(app)
#
# ESP-IDF reads version.txt next to the top-level CMakeLists.txt as PROJECT_VER, so the app
# description and the code (main/version.h) carry the same version.
#
# git_version(OUTPUT <file>... [PREFIX <macro prefix>])
#   OUTPUT  Files to write, relative to the current source folder. The extension picks the
#           format: .txt (the version and a line feed), .h or .hpp (VERSION_MAJOR, _MINOR,
#           _PATCH, _BUILD, _STRING, _NUMERIC_STRING), .cs. Git must ignore them.
#   PREFIX  The prefix of the header macros, for example FW_ for FW_VERSION_MAJOR.
# Sets GIT_VERSION (the full version, for example 1.2.3-4-g1a2b3c4) in the caller's scope.
#
# Needs Windows PowerShell 3.0 or later, or PowerShell 7 (pwsh), and git. Without PowerShell
# it warns and writes nothing (ESP-IDF then falls back to its own git describe). CMake 3.10
# or later. A tracked file edited without git add shows -dirty after the next configure.

include_guard(GLOBAL)
set(_GIT_VERSION_DIR "${CMAKE_CURRENT_LIST_DIR}")

function(git_version)
    cmake_parse_arguments(PARSE_ARGV 0 _gv "" "PREFIX" "OUTPUT")
    if(NOT _gv_OUTPUT)
        message(FATAL_ERROR "git_version: OUTPUT needs at least one file.")
    endif()

    find_program(GIT_VERSION_POWERSHELL NAMES powershell pwsh)
    if(NOT GIT_VERSION_POWERSHELL)
        message(WARNING "git_version: neither powershell nor pwsh was found; the version files are not written.")
        return()
    endif()

    set(_outputs "")
    foreach(_file IN LISTS _gv_OUTPUT)
        get_filename_component(_path "${_file}" ABSOLUTE BASE_DIR "${CMAKE_CURRENT_SOURCE_DIR}")
        list(APPEND _outputs "${_path}")
    endforeach()
    # One comma-separated argument: Windows PowerShell -File passes a list as one string.
    string(REPLACE ";" "," _joined "${_outputs}")
    set(_command "${GIT_VERSION_POWERSHELL}" -NoProfile -NonInteractive -ExecutionPolicy Bypass
        -File "${_GIT_VERSION_DIR}/Update-GitVersion.ps1" -OutputPath "${_joined}")
    if(_gv_PREFIX)
        list(APPEND _command -Prefix "${_gv_PREFIX}")
    endif()

    execute_process(COMMAND ${_command}
        WORKING_DIRECTORY "${CMAKE_CURRENT_SOURCE_DIR}"
        RESULT_VARIABLE _result
        OUTPUT_VARIABLE _out
        ERROR_VARIABLE _err)
    if(NOT _result EQUAL 0)
        message(FATAL_ERROR "git_version: Update-GitVersion.ps1 failed (${_result}):\n${_err}${_out}")
    endif()

    # Each written file reports "Update-GitVersion: <version> -> <path> (<state>)".
    string(REGEX MATCH "Update-GitVersion: ([^ \r\n]+) ->" _match "${_out}")
    set(GIT_VERSION "${CMAKE_MATCH_1}" PARENT_SCOPE)
    message(STATUS "Version from git tags: ${CMAKE_MATCH_1}")

    _git_version_watch()
endfunction()

# Adds the git files that change with a commit, a checkout, a tag, or git add to the
# configure dependencies; only files that exist, because a missing one would make the
# build system configure on every build.
function(_git_version_watch)
    find_package(Git QUIET)
    if(NOT GIT_FOUND)
        return()
    endif()
    execute_process(COMMAND "${GIT_EXECUTABLE}" rev-parse --git-dir --git-common-dir
        WORKING_DIRECTORY "${CMAKE_CURRENT_SOURCE_DIR}"
        RESULT_VARIABLE _result
        OUTPUT_VARIABLE _out
        ERROR_QUIET
        OUTPUT_STRIP_TRAILING_WHITESPACE)
    if(NOT _result EQUAL 0)
        return()
    endif()
    string(REGEX REPLACE "\r?\n" ";" _dirs "${_out}")
    list(GET _dirs 0 _git_dir)
    list(GET _dirs 1 _common_dir)
    get_filename_component(_git_dir "${_git_dir}" ABSOLUTE BASE_DIR "${CMAKE_CURRENT_SOURCE_DIR}")
    get_filename_component(_common_dir "${_common_dir}" ABSOLUTE BASE_DIR "${CMAKE_CURRENT_SOURCE_DIR}")

    set(_watch "${_git_dir}/HEAD" "${_git_dir}/index" "${_common_dir}/packed-refs" "${_common_dir}/refs/tags")
    if(EXISTS "${_git_dir}/HEAD")
        file(STRINGS "${_git_dir}/HEAD" _head LIMIT_COUNT 1)
        if(_head MATCHES "^ref: (.+)$")
            list(APPEND _watch "${_common_dir}/${CMAKE_MATCH_1}")
        endif()
    endif()
    foreach(_path IN LISTS _watch)
        if(EXISTS "${_path}")
            set_property(DIRECTORY "${CMAKE_SOURCE_DIR}" APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${_path}")
        endif()
    endforeach()
endfunction()
