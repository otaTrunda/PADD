using System;
using System.Collections.Generic;
using System.Linq;
using GeneticSharp;

namespace PADD.DomainDependentSolvers.Zenotravel
{
	/// <summary>
	/// The same genetic algorithm as <see cref="ZenotravelGASolver"/> (assignment of persons to planes, fitness 1/plan length,
	/// tournament selection, single-point crossover 0.7, the same four mutations, 5% elitism, termination after a number of
	/// generations without improvement), implemented with GeneticSharp instead of GAF.
	/// Not used by default (ZenotravelSolver uses the GAF version): on the thesis zenotravel problems (10 runs each) it was
	/// 30-60% faster per run but its plans were slightly longer on some problems (e.g. pfile12: mean 21.7 vs 21.0,
	/// pfile20: 87.7 vs 86.7). Kept as an alternative, in case GAF (a .NET Framework library) stops working; may need tuning.
	/// </summary>
	class ZenotravelGeneticSharpSolver : ZenoLocalSearchSolver
	{
		int populationSize;
		int maxGenerationsWithoutImprovement;
		int currentGenerationsWithoutImprovement;
		int bestFitness;
		int[] bestIndividual;
		System.Diagnostics.Stopwatch totalTimeWatch;
		ZenoHillClimbingSolver hillClimber;

		/// <summary>Percentage of the population kept as elites (GAF's Elite(5)).</summary>
		const double elitePercentage = 5;

		public ZenotravelGeneticSharpSolver(Random r, int populationSize = 100, int maxGenerationsWithoutImprovement = 20) : base(r)
		{
			this.populationSize = populationSize;
			this.maxGenerationsWithoutImprovement = maxGenerationsWithoutImprovement;
		}

		protected void init()
		{
			this.bestFitness = int.MaxValue;
			this.bestIndividual = null;
			this.currentGenerationsWithoutImprovement = 0;
			this.hillClimber = new ZenoHillClimbingSolver(HillClimbingMode.FirstChoice, maxSteps: 10, random: r, restartsCount: 1);
			hillClimber.setProblem(problem);
		}

		protected override int[] doLocalSearch()
		{
			init();
			var adam = new AssignmentChromosome(generateRandom(), generateRandom, () => r.Next(geneMinVal, geneMaxVal));
			var population = new Population(populationSize, populationSize, adam);
			var mutation = new SequenceMutation(
				new ProbabilisticMutation(r, 0.5, singlePointMutationOf),
				new ProbabilisticMutation(r, () => currentGenerationsWithoutImprovement / (10d * maxGenerationsWithoutImprovement), replaceByRandom),
				new ProbabilisticMutation(r, 0.01, greedyPostprocess),
				new ProbabilisticMutation(r, 0.01, x => hillClimber.doOneIteration(x).sol));
			var ga = new GeneticAlgorithm(population, new FitnessFunction(this), new TournamentSelection(2, true), new OnePointCrossover(), mutation)
			{
				CrossoverProbability = 0.7f,
				// each of the mutations decides itself whether it is applied (like the separate GAF operators)
				MutationProbability = 1f,
				Reinsertion = new EliteReinsertion(elitePercentage),
				Termination = new NoImprovementTermination(this)
			};
			totalTimeWatch = System.Diagnostics.Stopwatch.StartNew();
			ga.Start();
			totalTimeWatch.Stop();
			return bestIndividual;
		}

		/// <summary>
		/// Fitness is 1 / plan length; the best individual found so far is remembered (as in the GAF version).
		/// </summary>
		double calculateFitness(int[] genes)
		{
			var length = eval(genes.ToList(), g => g);
			if (length < bestFitness)
			{
				bestFitness = length;
				bestIndividual = (int[])genes.Clone();
				currentGenerationsWithoutImprovement = 0;
			}
			return 1d / length;
		}

		bool terminationCriterion(IGeneticAlgorithm ga)
		{
			logMsg(() => "Generation: " + ga.GenerationsNumber + ",\twithout improvement: " + currentGenerationsWithoutImprovement +
				"\ttotal run time: " + totalTimeWatch.Elapsed.ToString() + "\tbest fitness: " + bestFitness + "\tdiversity: " + computeDiversity(((GeneticAlgorithm)ga).Population));
			if (currentGenerationsWithoutImprovement >= maxGenerationsWithoutImprovement)
				return true;
			currentGenerationsWithoutImprovement++;
			return false;
		}

		/// <summary>
		/// Diversity is 1 if there are no identical individuals in the population, 0 if all are identical, 0.5 if half of the population is unique and so on.
		/// </summary>
		static double computeDiversity(IPopulation population)
		{
			var chromosomes = population.CurrentGeneration.Chromosomes;
			var distinct = new HashSet<int[]>(chromosomes.Select(AssignmentChromosome.getValues), new Utils.ArrayInt_EqualityComparer());
			return (double)distinct.Count / chromosomes.Count;
		}

		int[] singlePointMutationOf(int[] genes)
		{
			genes[r.Next(genes.Length)] = r.Next(geneMinVal, geneMaxVal);
			return genes;
		}

		int[] replaceByRandom(int[] genes)
		{
			for (int i = 0; i < genes.Length; i++)
				genes[i] = r.Next(geneMinVal, geneMaxVal);
			return genes;
		}

		/// <summary>
		/// An assignment of persons to planes (one integer gene per person).
		/// </summary>
		class AssignmentChromosome : ChromosomeBase
		{
			readonly Func<int[]> createRandom;
			readonly Func<int> createRandomGene;

			public AssignmentChromosome(int[] genes, Func<int[]> createRandom, Func<int> createRandomGene) : base(genes.Length)
			{
				this.createRandom = createRandom;
				this.createRandomGene = createRandomGene;
				ReplaceGenes(0, genes.Select(g => new Gene(g)).ToArray());
			}

			public override Gene GenerateGene(int geneIndex) => new Gene(createRandomGene());

			public override IChromosome CreateNew() => new AssignmentChromosome(createRandom(), createRandom, createRandomGene);

			public override IChromosome Clone()
			{
				var clone = new AssignmentChromosome(getValues(this), createRandom, createRandomGene);
				clone.Fitness = Fitness;
				return clone;
			}

			public static int[] getValues(IChromosome chromosome) => chromosome.GetGenes().Select(g => (int)g.Value).ToArray();

			public static void setValues(IChromosome chromosome, int[] values) =>
				chromosome.ReplaceGenes(0, values.Select(v => new Gene(v)).ToArray());
		}

		class FitnessFunction : IFitness
		{
			readonly ZenotravelGeneticSharpSolver solver;
			public FitnessFunction(ZenotravelGeneticSharpSolver solver) { this.solver = solver; }
			public double Evaluate(IChromosome chromosome) => solver.calculateFitness(AssignmentChromosome.getValues(chromosome));
		}

		class NoImprovementTermination : ITermination
		{
			readonly ZenotravelGeneticSharpSolver solver;
			public NoImprovementTermination(ZenotravelGeneticSharpSolver solver) { this.solver = solver; }
			public bool HasReached(IGeneticAlgorithm geneticAlgorithm) => solver.terminationCriterion(geneticAlgorithm);
		}

		/// <summary>
		/// Applies a modification of the genes with the given probability (one of the GAF mutation operators of the original solver).
		/// </summary>
		class ProbabilisticMutation
		{
			readonly Random r;
			readonly Func<double> probability;
			readonly Func<int[], int[]> modifier;

			public ProbabilisticMutation(Random r, double probability, Func<int[], int[]> modifier) : this(r, () => probability, modifier) { }

			public ProbabilisticMutation(Random r, Func<double> probability, Func<int[], int[]> modifier)
			{
				this.r = r;
				this.probability = probability;
				this.modifier = modifier;
			}

			public void apply(IChromosome chromosome)
			{
				if (r.NextDouble() > probability())
					return;
				AssignmentChromosome.setValues(chromosome, modifier(AssignmentChromosome.getValues(chromosome)));
			}
		}

		/// <summary>
		/// GeneticSharp applies a single mutation operator; this one applies the original mutations one after another.
		/// Only offspring are mutated, so the elites stay intact (as in the GAF version).
		/// </summary>
		class SequenceMutation : MutationBase
		{
			readonly ProbabilisticMutation[] mutations;
			public SequenceMutation(params ProbabilisticMutation[] mutations) { this.mutations = mutations; }

			protected override void PerformMutate(IChromosome chromosome, float probability)
			{
				foreach (var mutation in mutations)
					mutation.apply(chromosome);
			}
		}

		/// <summary>
		/// The new generation consists of the best <c>elitePercentage</c> % of the current generation, then the offspring, and if there
		/// are fewer offspring than needed (crossover is applied with probability 0.7), the best remaining individuals of the current generation.
		/// </summary>
		class EliteReinsertion : ReinsertionBase
		{
			readonly double elitePercentage;

			public EliteReinsertion(double elitePercentage) : base(canCollapse: true, canExpand: true)
			{
				this.elitePercentage = elitePercentage;
			}

			protected override IList<IChromosome> PerformSelectChromosomes(IPopulation population, IList<IChromosome> offspring, IList<IChromosome> parents)
			{
				int size = population.MinSize;
				var current = population.CurrentGeneration.Chromosomes.OrderByDescending(c => c.Fitness ?? 0).ToList();
				int eliteCount = (int)Math.Round(size * elitePercentage / 100);
				var result = current.Take(eliteCount).ToList();
				result.AddRange(offspring.Take(size - result.Count));
				result.AddRange(current.Skip(eliteCount).Take(size - result.Count));
				return result;
			}
		}
	}
}
