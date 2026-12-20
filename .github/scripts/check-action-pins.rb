require "yaml"

def pinned?(ref)
  return false unless ref.is_a?(String)
  return true if ref.start_with?("./")
  return ref.match?(/@sha256:[0-9a-f]{64}\z/i) if ref.start_with?("docker://")

  ref.match?(/@[0-9a-f]{40}\z/i)
end

errors = []
Dir.glob(".github/workflows/*.{yml,yaml}", File::FNM_DOTMATCH).each do |file|
  workflow = YAML.safe_load_file(file, aliases: true)
  workflow.fetch("jobs").each do |name, job|
    # Reusable workflows use job-level references. Actions use step-level references.
    [job, *job.fetch("steps", [])].each do |entry|
      next unless entry.key?("uses")

      ref = entry["uses"]
      errors << "#{file} (#{name}): unpinned reference #{ref.inspect}" unless pinned?(ref)
    end
  end
end
abort errors.join("\n") unless errors.empty?
